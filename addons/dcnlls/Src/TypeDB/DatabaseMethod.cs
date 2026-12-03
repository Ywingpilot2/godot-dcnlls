using System;
using System.Linq;
using System.Reflection;
using Expression = System.Linq.Expressions.Expression;

namespace DCNLLS.TypeDB;

public record DatabaseMethod : DatabaseAttributable
{
    public string Name { get; }
    public MethodInfo UnderlyingMethod { get; }
    
    public ParameterInfo[] Parameters { get; }
    public string[] ParameterTypes { get; }
    
    public string ReturnType { get; }
    
    public Type DelegateType { get; }
    
    public DatabaseMethod(MethodInfo underlyingMethod) : base([..underlyingMethod.GetCustomAttributes<Attribute>()])
    {
        Name = underlyingMethod.Name;
        UnderlyingMethod = underlyingMethod;
        Parameters = underlyingMethod.GetParameters();
        ParameterTypes = [.. Parameters.Select(parameter => parameter.ParameterType.Name)];

        DelegateType = Expression.GetDelegateType([
            .. UnderlyingMethod.GetParameters().Select(p => p.ParameterType).Concat([underlyingMethod.ReturnType])
        ]);
        
        ReturnType = underlyingMethod.ReturnType.Name;
    }

    public void Invoke(object taget, params object[] args)
    {
        CreateDelegate(taget).DynamicInvoke(args);
    }

    public T? Invoke<T>(object target, params object[] args)
    {
        return (T?)CreateDelegate(target).DynamicInvoke(args);
    }

    public Delegate CreateDelegate(object target)
    {
        return UnderlyingMethod.CreateDelegate(DelegateType, target);
    }

    public override string ToString()
    {
        return $"{ReturnType} {Name}({string.Join(',', ParameterTypes)})";
    }
}