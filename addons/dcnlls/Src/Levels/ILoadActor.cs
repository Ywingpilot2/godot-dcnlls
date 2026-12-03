using System.Threading.Tasks;
using Godot;

namespace DCNLLS.Levels;

public interface ILoadActor
{
    public Task<Error> Load();
}