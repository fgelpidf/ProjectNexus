---
paths:
  - "Assets/**/*.cs"
---
# Unity C# rules

- Use namespace `ProjectNexus` and subnamespaces by feature.
- Use Unity-compatible C# APIs; do not assume APIs from the latest .NET desktop runtime.
- Serialize private configuration with `[SerializeField]`.
- Do not put mutable game balance values in code when they belong in ScriptableObjects.
- Separate pure domain logic from MonoBehaviour where that improves testability.
- Do not allocate unnecessarily in Update/FixedUpdate.
- Validate required references and produce actionable errors.
- Avoid hidden execution-order dependencies and static state that survives Play Mode transitions.
- Keep runtime assemblies free of `UnityEditor` references.
