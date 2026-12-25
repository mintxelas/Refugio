import { useLocalSearchParams } from 'expo-router';
import { EventEdit } from '@/screens/calendar/event-edit';

export default function EventRoute() {
  const { id } = useLocalSearchParams<{ id: string }>();
  return <EventEdit eventId={Number(id)} />;
}
