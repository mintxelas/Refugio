import { useLocalSearchParams } from 'expo-router';
import { MedicalRecordEdit } from '@/screens/health/medical-record-edit';

export default function MedicalRecordEditRoute() {
  const { id, recordId } = useLocalSearchParams<{ id: string; recordId: string }>();
  return <MedicalRecordEdit dogId={Number(id)} recordId={Number(recordId)} />;
}
