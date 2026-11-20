using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Hands services to spawned objects. GameInstaller lists the services with Provide;
/// after that, any component in a spawned object that implements IInjectable for one
/// of them receives it. A new service is one more Provide line, with no change here.
/// </summary>
public sealed class SpawnInitializer : ISpawnInitializer
{
    private readonly List<Action<GameObject>> injectors = new List<Action<GameObject>>();

    public SpawnInitializer Provide<T>(T service)
    {
        injectors.Add(root =>
        {
            foreach (IInjectable<T> target in root.GetComponentsInChildren<IInjectable<T>>(true))
                target.Inject(service);
        });
        return this;
    }

    public void Initialize(GameObject root)
    {
        foreach (Action<GameObject> inject in injectors)
            inject(root);
    }
}
