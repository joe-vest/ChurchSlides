using ChurchSlides.Domain;
using ChurchSlides.Domain.Model;
using ChurchSlides.Storage;

namespace ChurchSlides.Engine.Check;

/// <summary>
/// Dismissing check warnings and Show again (CHK-002, C6.2 decision 5), read-modify-write on the Service state file so
/// the Mode and the rest are kept (LIB-013). A failed save is logged and returns false; it never throws.
/// </summary>
public sealed class CheckDismissals(IServiceStateRepository states, Action<string> log)
{
    public ServiceState Load(Id<Service> serviceId)
    {
        try
        {
            return states.Load(serviceId).State;
        }
        catch (Exception ex)
        {
            log($"Service state for {serviceId}: dismissals not read ({ex.Message}).");
            return ServiceState.Defaults(serviceId);
        }
    }

    public bool Dismiss(Id<Service> serviceId, CheckWarning warning) => Change(serviceId, "a dismissal", state =>
        ServiceCheck.IsDismissed(warning, state)
            ? state
            : state with { Dismissals = state.Dismissals.Add(new CheckDismissal { Rule = warning.Rule, Target = warning.Target }) });

    /// <summary>Clears every dismissal of this Service.</summary>
    public bool ShowAgain(Id<Service> serviceId) => Change(serviceId, "Show again", state => state with { Dismissals = [] });

    private bool Change(Id<Service> serviceId, string what, Func<ServiceState, ServiceState> change)
    {
        try
        {
            var current = states.Load(serviceId).State;
            var changed = change(current);
            if (changed == current) return true;

            var result = states.Save(changed);
            if (!result.Succeeded) log($"Service state for {serviceId}: {what} was not saved ({result.Outcome} {result.Error}).");
            return result.Succeeded;
        }
        catch (Exception ex)
        {
            log($"Service state for {serviceId}: {what} was not saved ({ex.Message}).");
            return false;
        }
    }
}
