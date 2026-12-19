using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace PopAndProfit
{
    // Attached only in the test scene. Visits keep the current run and its ledger intact.
    public sealed class TestScenarios : MonoBehaviour
    {
        [SerializeField] private Transform[] stations;
        [SerializeField] private BottleHopper[] hoppers;
        [SerializeField] private Bottle bottle, can;
        [SerializeField] private BottleStock stock;
        [SerializeField] private PlayerInventory inventory;
        [SerializeField] private EquipmentShop shop;
        [SerializeField] private ConveyorSegment[] bends;
        private TestTaskMenu menu;
        private PlayerMovement player;

        private void Start()
        {
            foreach (var bend in bends) bend.SetShape(bend.Shape);
        }

        internal void BuildMenu(RectTransform panel, TestTaskMenu owner, PlayerMovement movement)
        {
            menu = owner;
            player = movement;
            panel.anchoredPosition = new Vector2(235, 19);
            panel.GetComponent<Image>().color = new Color32(17,33,47,255);
            var selector = PrototypePanelLayout.Panel(panel, "Scenario selector", new Vector2(450,500));
            selector.anchoredPosition = new Vector2(-545,0);
            selector.GetComponent<Image>().color = new Color32(12,40,49,255);
            var title = PrototypePanelLayout.Text(selector,"ТЕСТОВИЙ ЦЕХ",new Vector2(0,207),new Vector2(390,42),28);
            title.fontStyle = FontStyles.Bold;
            title.color = new Color32(131,227,205,255);
            string[] labels = { "01   Ручна гра", "02   Виробнича лінія", "03   Бракує конвеєра", "04   Повороти конвеєра", "05   Вільне будівництво" };
            string[] notes = { "Візьміть напій, відкрийте, перевірте код і здайте тару.", "Проведіть пляшки й банки через усі машини.", "B — конвеєр. R — направо в жовтому проміжку.", "Простежте за партією на двох поворотах.", "B — 20 секцій і по 3 машини кожного виду." };
            for (int i=0;i<labels.Length;i++)
            {
                int index=i;
                float y=150-i*71;
                var button=PrototypePanelLayout.Button(selector,labels[i],new Vector2(0,y),new Vector2(396,39),()=>Visit(index));
                button.GetComponent<Image>().color=new Color32(30,99,101,255);
                PrototypePanelLayout.Text(selector,notes[i],new Vector2(0,y-31),new Vector2(394,22),15);
            }
            PrototypePanelLayout.Button(selector,"Скинути весь тестовий цех",new Vector2(0,-207),new Vector2(396,38),ResetFloor);
        }

        public void Visit(int index)
        {
            if (!menu.IsOpen || index<0 || index>=stations.Length) return;
            if (index==2 || index==4) shop.SupplyTestKit();
            if (index>=1 && index<=3)
            {
                var hopper=hoppers[index-1];
                int count=Mathf.Min(6,hopper.Capacity-hopper.Count);
                for(int i=0;i<count;i++)
                {
                    var item=Instantiate(i%2==0 ? bottle : can);
                    item.Initialize(inventory,stock.Ledger);
                    if (!hopper.TryReceive(item)) { Destroy(item.gameObject); break; }
                }
            }
            player.VisitTestStation(stations[index]);
            menu.SetOpen(false);
        }

        private void ResetFloor()
        {
            var scene=gameObject.scene;
#if UNITY_EDITOR
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(scene.path, new LoadSceneParameters(LoadSceneMode.Single));
#else
            SceneManager.LoadScene(scene.buildIndex);
#endif
        }
    }
}
