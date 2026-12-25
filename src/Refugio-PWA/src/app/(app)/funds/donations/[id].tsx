import { useLocalSearchParams } from 'expo-router';
import { DonationEdit } from '@/screens/funds/donation-edit';

export default function DonationEditRoute() {
  const { id } = useLocalSearchParams<{ id: string }>();
  return <DonationEdit donationId={Number(id)} />;
}
