import { useLocalSearchParams } from 'expo-router';
import { DogEdit } from '@/screens/dogs/edit';

export default function DogEditRoute() {
  const { id } = useLocalSearchParams<{ id: string }>();
  return <DogEdit dogId={Number(id)} />;
}
