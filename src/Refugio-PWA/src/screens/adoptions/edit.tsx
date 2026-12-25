import { useRouter } from 'expo-router';
import { useState } from 'react';
import { ScrollView, StyleSheet, Text, View } from 'react-native';
import { adoptionsApi } from '@shared/api/adoptions';
import { actionErrorMessage } from '@shared/api/errors';
import { ADOPTION_STATUS_LABELS, FEE_PAYMENT_METHOD_LABELS } from '@shared/labels';
import type { AdoptionDto, AdoptionStatus, DogDto, FeePaymentMethod } from '@shared/types';
import { useAuth } from '@/auth/auth-context';
import { DateField } from '@/components/date-field';
import { DeleteButton } from '@/components/delete-button';
import { DogPhoto } from '@/components/dog-photo';
import { ChoiceField, FormErrors, TextField } from '@/components/fields';
import { form } from '@/components/form-styles';
import { Loading } from '@/components/loading';
import { PrimaryButton } from '@/components/primary-button';
import { SelectField } from '@/components/select-field';
import { SwitchField } from '@/components/switch-field';
import { confirm } from '@/confirm';
import { useLoad } from '@/hooks/use-load';
import { useSessionGuard } from '@/hooks/use-session-guard';
import { ApplicantFields, applicantBody, applicantErrors } from '@/screens/adoptions/applicant-fields';
import { colors, radius, spacing, typography } from '@/theme';

const statuses = (Object.keys(ADOPTION_STATUS_LABELS) as AdoptionStatus[]).map(s => ({ value: s, label: ADOPTION_STATUS_LABELS[s] }));
const paymentMethods = [
  { value: null, label: '— Forma de pago —' },
  ...(Object.keys(FEE_PAYMENT_METHOD_LABELS) as FeePaymentMethod[]).map(m => ({ value: m, label: FEE_PAYMENT_METHOD_LABELS[m] })),
];

const formOf = (a: AdoptionDto) => ({
  applicantName: a.applicantName, applicantEmail: a.applicantEmail ?? '', applicantPhone: a.applicantPhone ?? '',
  type: a.type, status: a.status, notes: a.notes ?? '',
  preAdoptionDate: a.preAdoptionDate?.slice(0, 10) ?? '', adoptionDate: a.adoptionDate?.slice(0, 10) ?? '',
  preAdoptionFeeCharged: a.preAdoptionFeeCharged, adoptionFeeCharged: a.adoptionFeeCharged,
  preAdoptionFeePaymentMethod: a.preAdoptionFeePaymentMethod, adoptionFeePaymentMethod: a.adoptionFeePaymentMethod,
});
type EditForm = ReturnType<typeof formOf>;

export function AdoptionEdit({ adoptionId }: { adoptionId: number }) {
  const { data, loading, failed } = useLoad(() => adoptionsApi.get(adoptionId), [adoptionId]);

  if (loading) return <Loading />;
  if (failed || !data) return <Text style={[form.error, styles.message]}>Adopción no encontrada.</Text>;
  return <EditView adoption={data} />;
}

function EditView({ adoption }: { adoption: AdoptionDto }) {
  const router = useRouter();
  const guard = useSessionGuard();
  const isManager = useAuth().user?.role === 'Manager';
  const [fields, setFields] = useState(formOf(adoption));
  const [errors, setErrors] = useState<string[]>([]);
  const [saving, setSaving] = useState(false);
  const set = <K extends keyof EditForm>(field: K, value: EditForm[K]) => setFields(f => ({ ...f, [field]: value }));

  const save = async () => {
    const errs = applicantErrors(fields);
    setErrors(errs);
    if (errs.length) return;
    setSaving(true);
    try {
      await guard(adoptionsApi.update(adoption.id, {
        ...applicantBody(fields), status: fields.status, notes: fields.notes.trim() || null,
        preAdoptionDate: fields.preAdoptionDate || null, adoptionDate: fields.adoptionDate || null,
        preAdoptionFeeCharged: fields.preAdoptionFeeCharged, adoptionFeeCharged: fields.adoptionFeeCharged,
        preAdoptionFeePaymentMethod: fields.preAdoptionFeePaymentMethod, adoptionFeePaymentMethod: fields.adoptionFeePaymentMethod,
      }));
      router.dismissTo('/adoptions');
    } catch {
      setErrors(['Error al guardar.']);
      setSaving(false);
    }
  };

  const remove = async () => {
    if (!(await confirm('¿Eliminar esta adopción?'))) return;
    try {
      await guard(adoptionsApi.delete(adoption.id));
      router.dismissTo('/adoptions');
    } catch (e) {
      setErrors([actionErrorMessage(e)]);
    }
  };

  return (
    <ScrollView style={styles.page} contentContainerStyle={styles.content} keyboardShouldPersistTaps="handled">
      {adoption.dog ? <DogSummary dog={adoption.dog} /> : null}
      <FormErrors errors={errors} />
      <ApplicantFields form={fields} onChange={changes => setFields(f => ({ ...f, ...changes }))} />
      <ChoiceField label="Estado" value={fields.status} choices={statuses} onChange={s => set('status', s)} />
      <TextField label="Notas" multiline value={fields.notes} onChange={v => set('notes', v)} />
      <DateField label="Fecha de pre-adopción" value={fields.preAdoptionDate} onChange={v => set('preAdoptionDate', v)} />
      <DateField label="Fecha de adopción" value={fields.adoptionDate} onChange={v => set('adoptionDate', v)} />
      <SwitchField label="Cuota pre-adopción cobrada" value={fields.preAdoptionFeeCharged} onChange={v => set('preAdoptionFeeCharged', v)} />
      <SelectField label="Forma de pago pre-adopción" placeholder="— Forma de pago —" value={fields.preAdoptionFeePaymentMethod}
        options={paymentMethods} onChange={m => set('preAdoptionFeePaymentMethod', m)} />
      <SwitchField label="Cuota de adopción cobrada" value={fields.adoptionFeeCharged} onChange={v => set('adoptionFeeCharged', v)} />
      <SelectField label="Forma de pago de adopción" placeholder="— Forma de pago —" value={fields.adoptionFeePaymentMethod}
        options={paymentMethods} onChange={m => set('adoptionFeePaymentMethod', m)} />
      {isManager ? <PrimaryButton label="Guardar" busy={saving} onPress={save} /> : null}
      {isManager ? <DeleteButton onPress={remove} /> : null}
    </ScrollView>
  );
}

function DogSummary({ dog }: { dog: DogDto }) {
  return (
    <View style={styles.dog}>
      <DogPhoto url={dog.photoUrl} size={48} />
      <View>
        <Text style={styles.dogName}>{dog.name}</Text>
        <Text style={styles.breed}>{dog.breed}</Text>
      </View>
    </View>
  );
}

const styles = StyleSheet.create({
  page: { flex: 1, backgroundColor: colors.background },
  content: { padding: spacing.marginMobile, gap: spacing.sm },
  message: { margin: spacing.marginMobile },
  dog: {
    flexDirection: 'row', alignItems: 'center', gap: spacing.sm, padding: spacing.md, borderRadius: radius.xl,
    backgroundColor: colors.surfaceContainerLowest, borderWidth: 1, borderColor: colors.outlineVariant,
  },
  dogName: { ...typography.labelMd, color: colors.onSurface },
  breed: { ...typography.bodySm, color: colors.onSurfaceVariant },
});
