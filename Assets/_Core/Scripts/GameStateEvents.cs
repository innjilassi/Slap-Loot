using System;
using UnityEngine;

[CreateAssetMenu(menuName = "Events/Game State Events")]
public class GameStateEvents : ScriptableObject
{
    public event Action OnPaused;
    public event Action OnResumed;

    public void RaisePaused()  => OnPaused?.Invoke();
    public void RaiseResumed() => OnResumed?.Invoke();
}