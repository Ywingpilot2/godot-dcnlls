using System.Threading.Tasks;
using Godot;

namespace DCNLLS.Extensions;

public static class SignalExtensions
{
    public static async Task<Variant[]> WaitForSignal(this SignalAwaiter awaiter)
    {
        Variant[]? a = await awaiter;
        return a;
    }
}