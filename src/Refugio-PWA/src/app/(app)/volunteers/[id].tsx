import { useLocalSearchParams } from 'expo-router';
import { VolunteerEdit } from '@/screens/volunteers/edit';

export default function VolunteerRoute() {
  const { id } = useLocalSearchParams<{ id: string }>();
  return <VolunteerEdit volunteerId={Number(id)} />;
}
