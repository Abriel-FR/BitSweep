namespace HubWarden.Core.Health;

/// <summary>Antivirus state from Windows Security Center's product list (WMI root\\SecurityCenter2, AntiVirusProduct).</summary>
public static class AntivirusProducts
{
    /// <summary>
    /// Reads productState as Security Center documents it in practice: bits 12-15 = real-time state
    /// (1 on, 2 snoozed, 3 expired, 0 off), bits 4-7 = definitions (0 up to date).
    /// </summary>
    public static SecurityCheck? Read(IReadOnlyList<(string Name, int State)> products)
    {
        if (products.Count == 0)
        {
            return null;
        }

        static int RealTime(int state) => (state >> 12) & 0xF;
        static bool Outdated(int state) => ((state >> 4) & 0xF) != 0;

        var on = products.Where(p => RealTime(p.State) == 1).ToList();
        if (on.Count > 0)
        {
            var current = on.FirstOrDefault(p => !Outdated(p.State));
            return current.Name is not null
                ? new SecurityCheck("antivirus", "Antivirus", SecurityState.Good, current.Name)
                : new SecurityCheck("antivirus", "Antivirus", SecurityState.Warning, $"{on[0].Name}: definitions out of date");
        }

        var snoozed = products.FirstOrDefault(p => RealTime(p.State) == 2);
        if (snoozed.Name is not null)
        {
            return new SecurityCheck("antivirus", "Antivirus", SecurityState.Warning, $"{snoozed.Name}: paused");
        }

        var name = products[0].Name;
        return RealTime(products[0].State) == 3
            ? new SecurityCheck("antivirus", "Antivirus", SecurityState.Off, $"{name}: subscription expired")
            : new SecurityCheck("antivirus", "Antivirus", SecurityState.Off, $"{name}: real-time protection is off");
    }

}
