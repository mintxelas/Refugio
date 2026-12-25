import { useLocalSearchParams } from 'expo-router';
import { DogDetail } from '@/screens/dogs/detail';

export default function DogDetailRoute() {
  const { id } = useLocalSearchParams<{ id: string }>();
  return <DogDetail dogId={Number(id)} />;
}
