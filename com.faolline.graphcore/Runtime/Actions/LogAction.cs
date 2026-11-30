using Faolline.GraphLogging;
using UnityEngine;

namespace Faolline.GraphCore
{
    /// <summary>Universal action: logs a configurable message to the Unity console when executed. Canonical home in
    /// GraphCore; downstream libs subclass this. A Log action is placed on purpose, so its message is always shown
    /// (<see cref="Logging.Report"/>), whatever the Info settings.</summary>
    [CreateAssetMenu(menuName = "Faolline/Actions/Log", fileName = "LogAction")]
    public class LogAction : BaseAction
    {
        [SerializeField, Tooltip("Message logged to the Unity console when this action executes (always shown).")]
        private string _message;

        [SerializeField, Tooltip("GraphLogging category of the message: its part before the first '.' prefixes the " +
            "console line ([GraphCore] …).")]
        private string _category = "GraphCore.LogAction";

        /// <summary>The message logged to the console when this action executes.</summary>
        public string Message { get => _message; set => _message = value; }

        /// <summary>The GraphLogging category this action's message logs under.</summary>
        public string Category { get => _category; set => _category = value; }

        /// <inheritdoc/>
        public override void Execute(BaseContext context) => Logging.Report(_category, _message);   // placed on purpose: always shown
    }
}
