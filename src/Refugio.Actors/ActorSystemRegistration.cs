using Akka.Actor;
using Akka.Hosting;
using Microsoft.Extensions.DependencyInjection;

namespace Refugio.Actors;

/// <summary>
/// The actor layer exists for two reasons:
/// (1) writes to one aggregate are serialized through that actor's mailbox, so concurrent
///     requests cannot interleave read-modify-write cycles on the same aggregate;
/// (2) ReminderActor runs the daily vet-appointment digest on an actor timer.
/// Reads bypass the actors and go straight to the CQRS query services (see IReadQueries).
/// </summary>
public static class ActorSystemRegistration
{
    public const string SystemName = "refugio";

    /// <summary>One actor per aggregate; each delegates to the scoped application service.</summary>
    public static IServiceCollection AddShelterActors(this IServiceCollection services) =>
        services.AddAkka(SystemName, builder => builder.WithActors((system, registry, resolver) =>
        {
            registry.Register<DogActor>(system.ActorOf(resolver.Props<DogActor>(), "dog"));
            registry.Register<MedicalRecordActor>(system.ActorOf(resolver.Props<MedicalRecordActor>(), "medical-record"));
            registry.Register<MedicationActor>(system.ActorOf(resolver.Props<MedicationActor>(), "medication"));
            registry.Register<AdoptionActor>(system.ActorOf(resolver.Props<AdoptionActor>(), "adoption"));
            registry.Register<VolunteerActor>(system.ActorOf(resolver.Props<VolunteerActor>(), "volunteer"));
            registry.Register<ShelterEventActor>(system.ActorOf(resolver.Props<ShelterEventActor>(), "event"));
            registry.Register<TaskActor>(system.ActorOf(resolver.Props<TaskActor>(), "task"));
            registry.Register<DonationActor>(system.ActorOf(resolver.Props<DonationActor>(), "donation"));
            registry.Register<ExpenseActor>(system.ActorOf(resolver.Props<ExpenseActor>(), "expense"));
            registry.Register<GoalActor>(system.ActorOf(resolver.Props<GoalActor>(), "goal"));
            registry.Register<SettingsActor>(system.ActorOf(resolver.Props<SettingsActor>(), "settings"));
            system.ActorOf(resolver.Props<ReminderActor>(), "reminder");
        }));
}
