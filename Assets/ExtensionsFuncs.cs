using System;

public static class ExtensionsFuncs {
    public static string GenerateUniqueID(string url_add="New")
    {
        return Guid.NewGuid().ToString("N");
    }
}
