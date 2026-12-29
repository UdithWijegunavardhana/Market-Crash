using System.Linq;
using MarketCrash.UI;
using UnityEngine;
using UnityEngine.UIElements;

namespace MarketCrash.World
{
    /// <summary>
    /// Taps on the 3D world: farmers cheer when tapped, and plots and animals of your own farm go to the screen on show. It
    /// listens on the "tags" layer behind the panels, so a tap on a panel never reaches the world.
    /// </summary>
    public class WorldTaps : MonoBehaviour
    {
        [SerializeField] private UIDocument document;
        [SerializeField] private CameraRig rig;
        [SerializeField] private CameraGestures gestures;
        [SerializeField] private Village village;
        [SerializeField] private GameScreen gameScreen;
        [SerializeField] private VillageScreen villageScreen;

        private VisualElement layer;

        public void Configure(UIDocument uiDocument, CameraRig cameraRig, CameraGestures cameraGestures, Village worldVillage, GameScreen game, VillageScreen saved)
        {
            document = uiDocument;
            rig = cameraRig;
            gestures = cameraGestures;
            village = worldVillage;
            gameScreen = game;
            villageScreen = saved;
        }

        private void Start()
        {
            layer = document.rootVisualElement.Q("tags");
            layer.RegisterCallback<ClickEvent>(OnClick);
        }

        private void OnDestroy() => layer?.UnregisterCallback<ClickEvent>(OnClick);

        private void OnClick(ClickEvent click)
        {
            if (gestures.WasDrag) return;
            var size = layer.panel.visualTree.layout.size;
            var ray = rig.View.ViewportPointToRay(new Vector3(click.position.x / size.x, 1f - click.position.y / size.y));
            var farmer = village.Residents.Select(resident => resident.Farmer).FirstOrDefault(f => f.IsHit(ray));
            if (farmer != null)
            {
                farmer.Greet();
                return;
            }
            var animal = village.Farms[0].Estate.AnimalAt(ray);
            if (animal >= 0)
            {
                villageScreen.TapAnimal(animal);
                return;
            }
            var plot = village.Farms[0].PlotAt(ray);
            if (plot < 0) return;
            gameScreen.TapPlot(plot);
            villageScreen.TapPlot(plot);
        }
    }
}
