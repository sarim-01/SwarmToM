using UnityEngine;

namespace SwarmToM
{
    public static class UiFont
    {
        static Font _cached;

        public static Font Resolve()
        {
            if (_cached != null) return _cached;

            _cached = TryBuiltin("LegacyRuntime.ttf");

            if (_cached == null) _cached = TryBuiltin("Arial.ttf");

            if (_cached == null)
            {
                _cached = Font.CreateDynamicFontFromOSFont("Arial", 32);
                if (_cached != null)
                    Debug.LogWarning("[UiFont] Falling back to the OS Arial font; " +
                                     "builtin fonts were unavailable.");
            }

            if (_cached == null)
                Debug.LogError("[UiFont] No font could be resolved. Labels and the " +
                               "alert panel will not render any text.");

            return _cached;
        }

        static Font TryBuiltin(string name)
        {
            try { return Resources.GetBuiltinResource<Font>(name); }
            catch (System.Exception) { return null; }
        }
    }
}
