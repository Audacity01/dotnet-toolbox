namespace DotnetToolbox.Json;

/// <summary>How <see cref="JsonMerge"/> combines two arrays found at the same path.</summary>
public enum JsonArrayMergeMode
{
    /// <summary>The overlay array replaces the base array (the usual rule for configuration files).</summary>
    Replace = 0,

    /// <summary>The overlay items are appended after the base items.</summary>
    Concat = 1,
}
