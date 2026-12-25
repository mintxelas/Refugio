import { useLocalSearchParams } from 'expo-router';
import { ExpenseEdit } from '@/screens/funds/expense-edit';

export default function ExpenseEditRoute() {
  const { id } = useLocalSearchParams<{ id: string }>();
  return <ExpenseEdit expenseId={Number(id)} />;
}
