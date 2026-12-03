using System;
using System.Collections.Immutable;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using DCNLLS.Levels;
using DCNLLS.Logic.Blueprints;
using DCNLLS.Logic.Effects;
using DCNLLS.Networking.LobbyManagement;
using Godot;

namespace DCNLLS;

[GlobalClass]
public partial class GameRoot : Node
{
    public static GameRoot Instance { get; private set; }
    public static bool QuitRequested { get; private set; }
    
    public static int EffectsFps { get; private set; }

    private static ImmutableList<Blueprint> _blueprints = ImmutableList<Blueprint>.Empty;
    private static ImmutableList<ILoopActor> _effects = ImmutableList<ILoopActor>.Empty;
    private static ImmutableList<SpawnedParticleEmitter> _particleEmitters = ImmutableList<SpawnedParticleEmitter>.Empty;

    public static void RegisterBlueprint(Blueprint blueprint)
    {
        _blueprints = _blueprints.Add(blueprint);
    }

    public static void UnregisterBlueprint(Blueprint blueprint)
    {
        _blueprints = _blueprints.Remove(blueprint);
    }

    public static void RegisterEffectLoop(ILoopActor actor)
    {
        _effects = _effects.Add(actor);
    }

    public static void UnregisterEffectLoop(ILoopActor actor)
    {
        _effects = _effects.Remove(actor);
    }

    public static void RegisterParticleEmitter(SpawnedParticleEmitter emitter)
    {
        _particleEmitters = _particleEmitters.Add(emitter);
    }

    public static void UnregisterParticleEmitter(SpawnedParticleEmitter emitter)
    {
        _particleEmitters = _particleEmitters.Remove(emitter);
    }
    
    private static CancellationTokenSource ProcessThreadsCancellationSource;
    private static Thread BlueprintThread;
    private static Thread EffectThread;

    private static void BlueprintThreadEntry(CancellationToken cancellationToken)
    {
        Stopwatch stopwatch = Stopwatch.StartNew();
        double delta = stopwatch.Elapsed.TotalSeconds;
        
        while (!cancellationToken.IsCancellationRequested)
        {
            ImmutableList<Blueprint> blueprints = _blueprints;
            for (int i = 0; i < blueprints.Count; i++)
            {
                Blueprint blueprint = blueprints[i];
                if (!IsInstanceValid(blueprint))
                    continue;

                try
                {
                    blueprint.LogicLoop(delta);
                }
                catch (Exception e)
                {
                    GD.PrintErr(e.ToString());
                }
            }

            delta = stopwatch.Elapsed.TotalSeconds;
            stopwatch.Restart();
        }
    }

    private static void EffectThreadEntry(CancellationToken cancellationToken)
    {
        Stopwatch stopwatch = Stopwatch.StartNew();
        double delta = stopwatch.Elapsed.TotalSeconds;
        
        while (!cancellationToken.IsCancellationRequested)
        {
            ImmutableList<ILoopActor> effects = _effects;
            for (int i = 0; i < effects.Count; i++)
            {
                ILoopActor effect = effects[i];
                if (!IsInstanceValid(effect as GodotObject))
                    _effects = _effects.Remove(effect);
                
                try
                {
                    effect.EffectsLoop(delta);
                }
                catch (Exception e)
                {
                    GD.PrintErr(e.ToString());
                }
            }

            delta = stopwatch.Elapsed.TotalSeconds;
            EffectsFps = Mathf.RoundToInt(1 / delta);
            stopwatch.Restart();
        }
    }

    public override void _EnterTree()
    {
        if (Engine.IsEditorHint())
            return;
        
        Instance = this;
        GetTree().AutoAcceptQuit = false;
        
        BlueprintThread = new Thread(o => BlueprintThreadEntry((CancellationToken)(o ?? throw new ArgumentNullException(nameof(o)))));
        ProcessThreadsCancellationSource = new CancellationTokenSource();
        BlueprintThread.Start(ProcessThreadsCancellationSource.Token);

        EffectThread = new Thread(o => EffectThreadEntry((CancellationToken)(o ?? throw new ArgumentNullException(nameof(o)))));
        EffectThread.Start(ProcessThreadsCancellationSource.Token);
        ProcessPriority = int.MinValue;
        ProcessPhysicsPriority = int.MinValue;
    }

    public override void _Process(double delta)
    {
        ImmutableList<SpawnedParticleEmitter> particleEmitters = _particleEmitters;
                
        for (int i = 0; i < particleEmitters.Count; i++)
        {
            SpawnedParticleEmitter effect = particleEmitters[i];
                
            try
            {
                effect.EffectsLoop(delta);
                if (!effect.Emitting)
                {
                    _particleEmitters = _particleEmitters.Remove(effect);
                    effect.Destroy();
                }
            }
            catch (Exception e)
            {
                GD.PrintErr(e.ToString());
            }
        }
    }

    public async override void _Notification(int what)
    {
        if (what == NotificationWMCloseRequest)
        {
            QuitRequested = true;
            await ProcessThreadsCancellationSource.CancelAsync();
            BlueprintThread.Join();
            EffectThread.Join();

            await Task.Delay(50);
            GetTree().Quit();
        }
        else if (what == Lobby.CLIENT_ABOUT_TO_LOAD)
        {
            ImmutableList<SpawnedParticleEmitter> particleEmitters = _particleEmitters;
            foreach (SpawnedParticleEmitter particleEmitter in particleEmitters)
            {
                particleEmitter.Destroy();
            }
            
            _particleEmitters = ImmutableList<SpawnedParticleEmitter>.Empty;
        }
    }
}