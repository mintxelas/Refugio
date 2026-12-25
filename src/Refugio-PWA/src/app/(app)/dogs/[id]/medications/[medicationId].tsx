import { useLocalSearchParams } from 'expo-router';
import { MedicationEdit } from '@/screens/health/medication-edit';

export default function MedicationEditRoute() {
  const { id, medicationId } = useLocalSearchParams<{ id: string; medicationId: string }>();
  return <MedicationEdit dogId={Number(id)} medicationId={Number(medicationId)} />;
}
