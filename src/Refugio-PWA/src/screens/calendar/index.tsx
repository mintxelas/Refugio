import { useLocalSearchParams, useRouter } from 'expo-router';
import { useState } from 'react';
import { Pressable, ScrollView, StyleSheet, Text, View } from 'react-native';
import { eventsApi } from '@shared/api/events';
import { localDate } from '@shared/dates';
import type { ShelterEventDto } from '@shared/types';
import { addDays, isOnDay, startOfWeek, weekDays, weekRange } from '@shared/week';
import { Card } from '@/components/card';
import { form } from '@/components/form-styles';
import { Icon } from '@/components/icon';
import { ListRow } from '@/components/list-row';
import { Loading } from '@/components/loading';
import { TextButton } from '@/components/text-button';
import { useLoad } from '@/hooks/use-load';
import { longDay, WeekStrip } from '@/screens/calendar/week-strip';
import { colors, spacing, typography } from '@/theme';

/** The web's week calendar: the week (its Monday) is in the URL as ?week=yyyy-MM-dd, this week by default. */
export function Calendar() {
  const { week } = useLocalSearchParams<{ week?: string }>();
  const weekStart = week ? new Date(`${week}T00:00:00`) : startOfWeek(new Date());
  return <Week key={localDate(weekStart)} weekStart={weekStart} />;
}

/** Today when it is in the week, else the week's Monday. */
const firstDay = (days: Date[]) => days.find(d => d.toDateString() === new Date().toDateString()) ?? days[0];

function Week({ weekStart }: { weekStart: Date }) {
  const router = useRouter();
  const days = weekDays(weekStart);
  const [day, setDay] = useState(() => firstDay(days));
  const { data: events, loading, failed } = useLoad(() => {
    const { from, to } = weekRange(weekStart);
    return eventsApi.list(from, to);
  }, []);
  const move = (weeks: number) => router.setParams({ week: localDate(addDays(weekStart, weeks * 7)) });
  const onDay = (d: Date) => (events ?? []).filter(e => isOnDay(e.startDateTime, d));

  return (
    <ScrollView style={styles.page} contentContainerStyle={styles.content}>
      <View style={styles.nav}>
        <Arrow icon="chevron_left" label="Semana anterior" onPress={() => move(-1)} />
        <Text style={styles.month}>{weekStart.toLocaleDateString('es-ES', { month: 'long', year: 'numeric' })}</Text>
        <Arrow icon="chevron_right" label="Semana siguiente" onPress={() => move(1)} />
      </View>
      <WeekStrip days={days} selected={day} busy={d => onDay(d).length > 0} onSelect={setDay} />
      {loading ? <Loading /> : failed ? <Text style={form.error}>Error al cargar los datos.</Text> : (
        <Agenda day={day} events={onDay(day)}
          onAdd={() => router.push({ pathname: '/calendar/events/new', params: { date: localDate(day) } })} />
      )}
    </ScrollView>
  );
}

const time = (dateTime: string) => new Date(dateTime).toLocaleTimeString('es-ES', { hour: 'numeric', minute: '2-digit' });

function Agenda({ day, events, onAdd }: { day: Date; events: ShelterEventDto[]; onAdd: () => void }) {
  return (
    <Card>
      <View style={styles.agendaHeader}>
        <Text style={styles.dayTitle}>{longDay(day)}</Text>
        <TextButton icon="add" label="Nuevo evento" onPress={onAdd} />
      </View>
      {events.length === 0 ? <Text style={styles.empty}>No hay eventos este día.</Text> : events.map(e => (
        <ListRow key={e.id} icon="event" iconColor={colors.primary} title={e.title}
          subtitle={[time(e.startDateTime), e.location].filter(Boolean).join(' · ')}
          href={{ pathname: '/calendar/events/[id]', params: { id: e.id } }} />
      ))}
    </Card>
  );
}

function Arrow({ icon, label, onPress }: { icon: string; label: string; onPress: () => void }) {
  return (
    <Pressable accessibilityRole="button" accessibilityLabel={label} onPress={onPress} style={styles.arrow} hitSlop={8}>
      <Icon name={icon} color={colors.onSurface} />
    </Pressable>
  );
}

const styles = StyleSheet.create({
  page: { flex: 1, backgroundColor: colors.background },
  content: { padding: spacing.marginMobile, gap: spacing.sm },
  nav: { flexDirection: 'row', alignItems: 'center', justifyContent: 'space-between' },
  month: { ...typography.labelMd, color: colors.onSurface },
  arrow: { padding: spacing.xs },
  agendaHeader: { flexDirection: 'row', alignItems: 'center', justifyContent: 'space-between', gap: spacing.sm },
  dayTitle: { ...typography.labelMd, color: colors.onSurface, flex: 1 },
  empty: { ...typography.bodySm, color: colors.onSurfaceVariant },
});
