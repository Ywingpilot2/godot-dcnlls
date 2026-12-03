using System;

namespace DCNLLS.Logic.Blueprints.Connections;

[AttributeUsage(AttributeTargets.Field | AttributeTargets.Property)]
public class InputPropertyAttribute : Attribute;

[AttributeUsage(AttributeTargets.Field | AttributeTargets.Property)]
public class OutputPropertyAttribute : Attribute;