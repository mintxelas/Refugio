import { Link } from 'expo-router';
import { useState } from 'react';
import { Pressable, ScrollView, StyleSheet, Text, View } from 'react-native';
import { dashboardApi } from '@shared/api/dashboard';
import { dogsApi } from '@shared/api/dogs';
import { actionErrorMessage } from '@shared/api/errors';
import { tasksApi } from '@shared/api/tasks';
import type { DogDto, ShelterTaskDto } from '@shared/types';
import { Card } from '@/components/card';
import { DogPhoto } from '@/components/dog-photo';
import { form } from '@/components/form-styles';
import { Icon } from '@/components/icon';
import { Loading } from '@/components/loading';
import { shortDate } from '@/dates';
import { useLoad } from '@/hooks/use-load';
import { useSessionGuard } from '@/hooks/use-session-guard';
import { Kpis } from '@/screens/home/kpis';
import { colors, radius, spacing, typography } from '@/theme';

/** The web's dashboard: figures, the first five pending tasks and six available dogs. */
export function Home() {
  const guard = useSessionGuard();
  const [actionError, setActionError] = useState<string | null>(null);
  const { data, setData, loading, failed } = useLoad(() => Promise.all([
    dashboardApi.getStats(), tasksApi.list(false), dogsApi.list(undefined, 'Available'),
  ]), []);

  if (loading) return <Loading />;
  if (failed || !data) return <Text style={[form.error, styles.message]}>Error al cargar el panel.</Text>;
  const [stats, allTasks, allDogs] = data;
  const tasks = allTasks.slice(0, 5);

  const completeTask = async (id: number) => {
    setActionError(null);
    try {
      await guard(tasksApi.complete(id));
      setData([stats, allTasks.filter(t => t.id !== id), allDogs]);
    } catch (e) {
      setActionError(actionErrorMessage(e));
    }
  };

  return (
    <ScrollView style={styles.page} contentContainerStyle={styles.content}>
      <View>
        <Text style={styles.greeting}>¡Buenos días!</Text>
        <Text style={styles.intro}>Esto es lo que está ocurriendo hoy en el refugio.</Text>
        <Text style={styles.date}>
          {new Date().toLocaleDateString('es-ES', { weekday: 'long', year: 'numeric', month: 'long', day: 'numeric' })}
        </Text>
        <Text style={styles.muted}>{`Gestionando ${stats.totalDogs} perros`}</Text>
      </View>
      <Kpis stats={stats} />
      <Card title="Tareas pendientes" action={<Text style={styles.muted}>{`${tasks.length} pendientes`}</Text>}>
        {actionError ? <Text style={form.error}>{actionError}</Text> : null}
        {tasks.length === 0
          ? <Text style={styles.empty}>Sin tareas pendientes.</Text>
          : tasks.map(t => <TaskRow key={t.id} task={t} onComplete={() => completeTask(t.id)} />)}
      </Card>
      <Card title="Perros recientes" action={<Link href="/dogs" style={styles.link} accessibilityRole="link">Ver todos</Link>}>
        {allDogs.length === 0
          ? <Text style={styles.empty}>No se encontraron perros.</Text>
          : allDogs.slice(0, 6).map(d => <DogRow key={d.id} dog={d} />)}
      </Card>
    </ScrollView>
  );
}

function TaskRow({ task, onComplete }: { task: ShelterTaskDto; onComplete: () => void }) {
  return (
    <View style={styles.row}>
      <Pressable accessibilityRole="button" accessibilityLabel={`Marcar completada: ${task.title}`} style={styles.check}
        onPress={onComplete} hitSlop={10}>
        <Icon name="check" size={14} color={colors.onSurfaceVariant} />
      </Pressable>
      <View style={styles.text}>
        <Text style={styles.title}>{task.title}</Text>
        <Text style={styles.muted}>{shortDate(task.dueDateTime)}</Text>
      </View>
    </View>
  );
}

function DogRow({ dog }: { dog: DogDto }) {
  return (
    <Link href={`/dogs/${dog.id}`} asChild>
      <Pressable style={styles.row} accessibilityRole="link" accessibilityLabel={dog.name}>
        <DogPhoto url={dog.photoUrl} size={40} />
        <View style={styles.text}>
          <Text style={styles.dogName}>{dog.name}</Text>
          <Text style={styles.muted}>{dog.breed}</Text>
        </View>
      </Pressable>
    </Link>
  );
}

const styles = StyleSheet.create({
  page: { flex: 1, backgroundColor: colors.background },
  content: { padding: spacing.marginMobile, gap: spacing.sm },
  message: { margin: spacing.marginMobile },
  greeting: { ...typography.headlineMd, color: colors.primary },
  intro: { ...typography.bodyMd, color: colors.onSurfaceVariant },
  date: { ...typography.labelMd, color: colors.secondary, marginTop: spacing.xs },
  muted: { ...typography.labelSm, color: colors.onSurfaceVariant },
  empty: { ...typography.bodySm, color: colors.onSurfaceVariant, textAlign: 'center', paddingVertical: spacing.sm },
  link: { ...typography.labelSm, color: colors.primary },
  row: { flexDirection: 'row', alignItems: 'center', gap: spacing.sm, paddingVertical: spacing.xs },
  check: {
    width: 24, height: 24, borderRadius: radius.default, borderWidth: 2, borderColor: colors.outlineVariant,
    alignItems: 'center', justifyContent: 'center',
  },
  text: { flex: 1 },
  title: { ...typography.bodySm, color: colors.onSurface },
  dogName: { ...typography.labelMd, color: colors.onSurface },
});
