using System.Threading.Tasks;
using MarketCrash.Net;
using UnityEngine;
using UnityEngine.UIElements;

namespace MarketCrash.UI
{
    /// <summary>
    /// Base for full-screen views driven by RoomSnapshot. Finds its element in Screens.uxml, shows or hides
    /// it on every snapshot, and redraws it while visible. Put screens on the same GameObject as the UIDocument.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public abstract class RoomScreen : MonoBehaviour
    {
        protected PartyClient Client { get; private set; }
        protected VisualElement Root { get; private set; }
        protected bool IsShown { get; private set; }

        private Label errorLabel;

        /// <summary>Name of this screen's instance in Screens.uxml.</summary>
        protected abstract string ScreenName { get; }

        /// <summary>Whether this screen owns the display for the given room (null when not in a room).</summary>
        protected abstract bool ShouldShow(RoomSnapshot room);

        /// <summary>Query elements and hook up buttons. Client is not available yet.</summary>
        protected abstract void Bind();

        /// <summary>Redraw from a snapshot. Only called while the screen is shown.</summary>
        protected virtual void Render(RoomSnapshot room) { }

        protected virtual void OnClientReady() { }

        protected void Run(Task action) => UiActions.Run(action, errorLabel);

        protected void ShowError(string message) => UiActions.SetError(errorLabel, message);

        private void OnEnable()
        {
            Root = GetComponent<UIDocument>().rootVisualElement.Q(ScreenName);
            errorLabel = Root.Q<Label>("error-label");
            Bind();
        }

        private void Start()
        {
            Client = PartyClient.Instance;
            if (Client == null)
            {
                Debug.LogError($"[{GetType().Name}] No PartyClient in the scene.");
                return;
            }
            OnClientReady();
            Client.StateChanged += OnStateChanged;
            Client.VillageChanged += OnVillageChanged;
            OnStateChanged(Client.Room);
        }

        protected virtual void OnDestroy()
        {
            if (Client == null) return;
            Client.StateChanged -= OnStateChanged;
            Client.VillageChanged -= OnVillageChanged;
        }

        private void OnVillageChanged(VillageSnapshot _) => OnStateChanged(Client.Room);

        private void OnStateChanged(RoomSnapshot room)
        {
            var show = ShouldShow(room);
            if (show != IsShown) ShowError("");
            IsShown = show;
            Root.EnableInClassList("hidden", !show);
            if (show) Render(room);
        }
    }
}
