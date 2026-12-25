import { useLocalSearchParams } from 'expo-router';
import { GoalEdit } from '@/screens/funds/goal-edit';

export default function GoalEditRoute() {
  const { id } = useLocalSearchParams<{ id: string }>();
  return <GoalEdit goalId={Number(id)} />;
}
