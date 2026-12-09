using Verger.Core.Logging;
using Verger.Core.Settings;

namespace Verger.Core.Modules;

/// <summary>Élément visible de Verger (barre, Dock, widgets, menu Démarrer), activable indépendamment (RG-02).</summary>
public interface IVergerModule
{
    string Name { get; }
    bool IsEnabledIn(VergerSettings settings);
    void Start();
    void Stop();
}

/// <summary>
/// Démarre et arrête les modules selon les réglages. Une erreur dans un module est consignée et
/// n'empêche pas les autres de tourner (NF-10). Gère aussi la pause (RG-06).
/// </summary>
public sealed class ModuleHost(IEnumerable<IVergerModule> modules, ILog log)
{
    private readonly List<IVergerModule> _modules = [.. modules];
    private readonly HashSet<IVergerModule> _running = [];
    private bool _applying;
    private bool _applyAgain;

    public bool IsPaused { get; private set; }

    public IReadOnlyCollection<string> Running => [.. _running.Select(m => m.Name)];

    /// <summary>Vrai si un module correspondant a bien démarré.</summary>
    public bool IsRunning(Func<IVergerModule, bool> match) => _running.Any(match);

    /// <summary>
    /// Applique les réglages : démarre les modules activés, arrête les autres. Un module qui enregistre les
    /// réglages pendant son démarrage relance Apply : l'appel est alors rejoué après la passe en cours,
    /// jamais imbriqué (sinon le module démarrerait deux fois).
    /// </summary>
    public void Apply(VergerSettings settings)
    {
        if (_applying)
        {
            _applyAgain = true;
            return;
        }
        _applying = true;
        try
        {
            do
            {
                _applyAgain = false;
                ApplyOnce(settings);
            }
            while (_applyAgain);
        }
        finally
        {
            _applying = false;
        }
    }

    private void ApplyOnce(VergerSettings settings)
    {
        foreach (var module in _modules)
        {
            var wanted = !IsPaused && Safe(module, "lire les réglages de", () => module.IsEnabledIn(settings));
            if (wanted && !_running.Contains(module))
            {
                if (Run(module, "démarrer", module.Start)) _running.Add(module);
            }
            else if (!wanted && _running.Contains(module))
            {
                Run(module, "arrêter", module.Stop);
                _running.Remove(module);
            }
        }
    }

    public void Pause(VergerSettings settings)
    {
        IsPaused = true;
        Apply(settings);
    }

    public void Resume(VergerSettings settings)
    {
        IsPaused = false;
        Apply(settings);
    }

    public void StopAll()
    {
        foreach (var module in _running.ToList())
            Run(module, "arrêter", module.Stop);
        _running.Clear();
    }

    /// <summary>Exécute une action pour le compte d'un module, en isolant ses erreurs.</summary>
    public bool Run(IVergerModule module, string verb, Action action)
    {
        try
        {
            action();
            return true;
        }
        catch (Exception ex)
        {
            log.Error($"Impossible de {verb} le module {module.Name}.", ex);
            return false;
        }
    }

    private bool Safe(IVergerModule module, string verb, Func<bool> read)
    {
        try
        {
            return read();
        }
        catch (Exception ex)
        {
            log.Error($"Impossible de {verb} {module.Name}.", ex);
            return false;
        }
    }
}
