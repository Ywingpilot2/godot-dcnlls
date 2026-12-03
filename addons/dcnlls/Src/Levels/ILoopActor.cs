namespace DCNLLS.Levels;

public interface ILoopActor
{
    public void AiLoop(double delta)
    {
    }
    
    public void LogicLoop(double delta)
    {
    }

    public void ModeLoop(double delta)
    {
    }
    
    public void VehicleLoop(double delta)
    {
    }

    public void ComponentFixedLoop(double delta)
    {
    }
    
    public void ComponentProcessLoop(double delta)
    {
    }
    
    public void EffectsLoop(double delta)
    {
    }
}