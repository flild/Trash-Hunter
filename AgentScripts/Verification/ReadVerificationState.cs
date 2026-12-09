using System;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Unity.Pipeline.Scripting;
using UnityEngine;

public static class ReadVerificationState
{
    public static object AutoTick()
    {
        var type = AppDomain.CurrentDomain.GetAssemblies()
            .Select(assembly => assembly.GetType("Unity.Pipeline.Editor.Commands.AutoTickCommand"))
            .Single(candidate => candidate != null);
        const BindingFlags flags = BindingFlags.Static | BindingFlags.NonPublic;
        return new
        {
            enabled = (bool)type.GetProperty("IsEnabled", flags).GetValue(null),
            intervalMs = (long)type.GetProperty("CurrentIntervalMs", flags).GetValue(null)
        };
    }

    public static async Task<object> Frames()
    {
        if (!Application.isPlaying)
            throw new InvalidOperationException("Frame verification requires Play Mode.");
        var first = Time.frameCount;
        await Wait.Until(() => Time.frameCount > first, timeoutMs: 12000,
            because: "the verification player advances frames");
        return new { frames = Time.frameCount - first };
    }
}