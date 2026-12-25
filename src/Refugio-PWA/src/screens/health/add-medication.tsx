import { useState } from 'react';
import { dogsApi } from '@shared/api/dogs';
import { localDate } from '@shared/dates';
import type { MedicationDto } from '@shared/types';
import { Card } from '@/components/card';
import { DateField } from '@/components/date-field';
import { FormErrors, TextField } from '@/components/fields';
import { ListRow, activeColor } from '@/components/list-row';
import { PrimaryButton } from '@/components/primary-button';
import { useSessionGuard } from '@/hooks/use-session-guard';
import { orNull, validateMedication } from '@/screens/health/rules';

const blank = () => ({ name: '', dosage: '', frequency: '', startDate: localDate(new Date()), endDate: '' });
type Fields = ReturnType<typeof blank>;

export function AddMedication({ dogId, medications, added }: {
  dogId: number;
  medications: MedicationDto[];
  added: (medication: MedicationDto) => void;
}) {
  const guard = useSessionGuard();
  const [fields, setFields] = useState(blank);
  const [errors, setErrors] = useState<string[]>([]);
  const [saving, setSaving] = useState(false);
  const set = (field: keyof Fields) => (value: string) => setFields(f => ({ ...f, [field]: value }));

  const submit = async () => {
    const errs = validateMedication(fields);
    setErrors(errs);
    if (errs.length) return;
    setSaving(true);
    try {
      added(await guard(dogsApi.createMedication(dogId, {
        name: fields.name.trim(), dosage: fields.dosage.trim(), frequency: fields.frequency.trim(),
        startDate: fields.startDate, endDate: orNull(fields.endDate),
      })));
      setFields(blank());
    } catch {
      setErrors(['Error al añadir el medicamento.']);
    } finally {
      setSaving(false);
    }
  };

  return (
    <Card title="Añadir medicamento">
      <FormErrors errors={errors} />
      <TextField label="Nombre" required value={fields.name} onChange={set('name')} />
      <TextField label="Dosis" required value={fields.dosage} onChange={set('dosage')} />
      <TextField label="Frecuencia" required value={fields.frequency} onChange={set('frequency')} />
      <DateField label="Fecha de inicio" value={fields.startDate} onChange={set('startDate')} />
      <DateField label="Fecha de fin" value={fields.endDate} onChange={set('endDate')} />
      <PrimaryButton label="Añadir medicamento" busy={saving} onPress={submit} />
      {medications.map(m => (
        <ListRow key={m.id} icon="medication" iconColor={activeColor(m)} title={`${m.name} — ${m.dosage}`}
          subtitle={`${m.frequency} · ${m.isActive ? 'Activo' : 'Inactivo'}`} href={`/dogs/${dogId}/medications/${m.id}`} />
      ))}
    </Card>
  );
}
