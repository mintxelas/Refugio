import { useRouter } from 'expo-router';
import { useState } from 'react';
import { StyleSheet, Text } from 'react-native';
import { actionErrorMessage } from '@shared/api/errors';
import { eventsApi } from '@shared/api/events';
import { localDate, localDateTime } from '@shared/dates';
import type { ShelterEventDto } from '@shared/types';
import { startOfWeek } from '@shared/week';
import { useAuth } from '@/auth/auth-context';
import { DateField } from '@/components/date-field';
import { DeleteButton } from '@/components/delete-button';
import { EditPage } from '@/components/edit-page';
import { TextField } from '@/components/fields';
import { form } from '@/components/form-styles';
import { Loading } from '@/components/loading';
import { confirm } from '@/confirm';
import { useLoad } from '@/hooks/use-load';
import { useSessionGuard } from '@/hooks/use-session-guard';
import { spacing } from '@/theme';

const hour = 3600000;

/** A new event starts on the chosen day at 9 or, with no day, now; either way it lasts an hour, as on the web. */
const newForm = (date?: string) => ({
  title: '', location: '', description: '', eventType: 'General', assignedVolunteers: '',
  startDateTime: date ? `${date}T09:00` : localDateTime(new Date()),
  endDateTime: date ? `${date}T10:00` : localDateTime(new Date(Date.now() + hour)),
});

const formOf = (e: ShelterEventDto) => ({
  title: e.title, location: e.location ?? '', description: e.description ?? '', eventType: e.eventType,
  assignedVolunteers: e.assignedVolunteers?.toString() ?? '',
  startDateTime: e.startDateTime.slice(0, 16), endDateTime: e.endDateTime.slice(0, 16),
});
type EventForm = ReturnType<typeof formOf>;

/** The calendar on the week holding an event's start, so the screen shows what was saved. */
const weekOf = (startDateTime: string) =>
  ({ pathname: '/calendar', params: { week: localDate(startOfWeek(new Date(startDateTime))) } }) as const;

/** A new event (no id; date is a yyyy-MM-dd day from the calendar) or an existing one. */
export function EventEdit({ eventId, date }: { eventId: number | null; date?: string }) {
  const { data, loading, failed } = useLoad(() => (eventId ? eventsApi.get(eventId) : Promise.resolve(null)), [eventId]);

  if (loading) return <Loading />;
  if (failed) return <Text style={[form.error, styles.message]}>Evento no encontrado.</Text>;
  return <EditView eventId={eventId} initial={data ? formOf(data) : newForm(date)} />;
}

function EditView({ eventId, initial }: { eventId: number | null; initial: EventForm }) {
  const router = useRouter();
  const guard = useSessionGuard();
  const isManager = useAuth().user?.role === 'Manager';
  const [fields, setFields] = useState(initial);
  const [errors, setErrors] = useState<string[]>([]);
  const [saving, setSaving] = useState(false);
  const set = (field: keyof EventForm) => (value: string) => setFields(f => ({ ...f, [field]: value }));

  const save = async () => {
    if (!fields.title.trim()) { setErrors(['El título es obligatorio.']); return; }
    setSaving(true);
    const body = {
      title: fields.title.trim(), startDateTime: fields.startDateTime, endDateTime: fields.endDateTime,
      location: fields.location.trim() || null, description: fields.description.trim() || null,
      eventType: fields.eventType, assignedVolunteers: fields.assignedVolunteers ? parseInt(fields.assignedVolunteers, 10) : null,
    };
    try {
      await guard(eventId ? eventsApi.update(eventId, body) : eventsApi.create(body));
      router.dismissTo(weekOf(fields.startDateTime));
    } catch {
      setErrors(['Error al guardar.']);
      setSaving(false);
    }
  };

  const remove = async (id: number) => {
    if (!(await confirm('¿Eliminar este evento?'))) return;
    try {
      await guard(eventsApi.delete(id));
      router.dismissTo(weekOf(initial.startDateTime));
    } catch (e) {
      setErrors([actionErrorMessage(e)]);
    }
  };

  return (
    <EditPage errors={errors} saving={saving} onSave={save}
      after={eventId && isManager ? <DeleteButton onPress={() => remove(eventId)} /> : null}>
      <TextField label="Título" required value={fields.title} onChange={set('title')} />
      <DateField label="Inicio" withTime value={fields.startDateTime} onChange={set('startDateTime')} />
      <DateField label="Fin" withTime value={fields.endDateTime} onChange={set('endDateTime')} />
      <TextField label="Tipo" value={fields.eventType} onChange={set('eventType')} placeholder="General, Formación, Adopción..." />
      <TextField label="Voluntarios necesarios" inputMode="numeric" value={fields.assignedVolunteers} onChange={set('assignedVolunteers')} />
      <TextField label="Lugar" value={fields.location} onChange={set('location')} />
      <TextField label="Descripción" multiline value={fields.description} onChange={set('description')} />
    </EditPage>
  );
}

const styles = StyleSheet.create({ message: { margin: spacing.marginMobile } });
