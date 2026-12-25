import { useLocalSearchParams } from 'expo-router';
import { EventEdit } from '@/screens/calendar/event-edit';

export default function NewEventRoute() {
  const { date } = useLocalSearchParams<{ date?: string }>();
  return <EventEdit eventId={null} date={date} />;
}
