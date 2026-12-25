import { useLocalSearchParams } from 'expo-router';
import { AdoptionEdit } from '@/screens/adoptions/edit';

export default function AdoptionEditRoute() {
  const { id } = useLocalSearchParams<{ id: string }>();
  return <AdoptionEdit adoptionId={Number(id)} />;
}
