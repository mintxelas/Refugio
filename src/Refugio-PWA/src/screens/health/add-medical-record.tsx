import { useState } from 'react';
import { dogsApi } from '@shared/api/dogs';
import type { MedicalRecordDto } from '@shared/types';
import { Card } from '@/components/card';
import { DateField } from '@/components/date-field';
import { FormErrors, TextField } from '@/components/fields';
import { ListRow } from '@/components/list-row';
import { PrimaryButton } from '@/components/primary-button';
import { shortDate } from '@/dates';
import { useSessionGuard } from '@/hooks/use-session-guard';
import { orNull, validateMedicalRecord } from '@/screens/health/rules';

const empty = { vetName: '', diagnosis: '', treatment: '', nextVisitDate: '' };

export function AddMedicalRecord({ dogId, records, added }: {
  dogId: number;
  records: MedicalRecordDto[];
  added: (record: MedicalRecordDto) => void;
}) {
  const guard = useSessionGuard();
  const [fields, setFields] = useState(empty);
  const [errors, setErrors] = useState<string[]>([]);
  const [saving, setSaving] = useState(false);
  const set = (field: keyof typeof empty) => (value: string) => setFields(f => ({ ...f, [field]: value }));

  const submit = async () => {
    const errs = validateMedicalRecord(fields);
    setErrors(errs);
    if (errs.length) return;
    setSaving(true);
    try {
      added(await guard(dogsApi.createMedicalRecord(dogId, {
        vetName: fields.vetName.trim(), diagnosis: fields.diagnosis.trim(), treatment: fields.treatment.trim(),
        notes: null, nextVisitDate: orNull(fields.nextVisitDate),
      })));
      setFields(empty);
    } catch {
      setErrors(['Error al añadir el registro.']);
    } finally {
      setSaving(false);
    }
  };

  return (
    <Card title="Añadir registro médico">
      <FormErrors errors={errors} />
      <TextField label="Veterinario" required value={fields.vetName} onChange={set('vetName')} />
      <TextField label="Diagnóstico" required value={fields.diagnosis} onChange={set('diagnosis')} />
      <TextField label="Tratamiento" required multiline value={fields.treatment} onChange={set('treatment')} />
      <DateField label="Próxima visita" value={fields.nextVisitDate} onChange={set('nextVisitDate')} />
      <PrimaryButton label="Añadir registro" busy={saving} onPress={submit} />
      {records.map(r => (
        <ListRow key={r.id} icon="medical_services" title={r.diagnosis} subtitle={`${r.vetName} · ${shortDate(r.visitDate)}`}
          href={`/dogs/${dogId}/medical/${r.id}`} />
      ))}
    </Card>
  );
}
