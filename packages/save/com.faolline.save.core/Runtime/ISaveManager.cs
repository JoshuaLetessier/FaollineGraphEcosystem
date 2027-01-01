using System.Collections.Generic;

namespace Faolline.Save
{
    /// <summary>
    /// Non-generic surface of SaveManager&lt;T&gt; (everything that doesn't need T in its
    /// signature). Lets SaveService operate on a save slot across every registered manager
    /// regardless of which T each one holds.
    /// </summary>
    public interface ISaveManager
    {
        void Delete(string key);
        void DeleteAll();
        bool Exists(string key);
        IEnumerable<string> GetAllKeys();
    }
}
