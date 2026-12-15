using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static PopAndProfit.PrototypePanelLayout;

namespace PopAndProfit
{
    public sealed partial class TerminalAutomationPanel
    {
        private GameObject home, navigation;
        private TMP_Text wallet;

        private static TerminalArt Art(Transform parent, TerminalArt.Design design, float x, float y, float width, float height)
        {
            var graphic = new GameObject(design.ToString(), typeof(RectTransform), typeof(TerminalArt)).GetComponent<TerminalArt>();
            graphic.rectTransform.SetParent(parent, false);
            graphic.rectTransform.sizeDelta = new Vector2(width, height);
            graphic.rectTransform.anchoredPosition = new Vector2(x, y);
            graphic.design = design;
            graphic.raycastTarget = design == TerminalArt.Design.Card;
            return graphic;
        }

        private static TMP_Text Heading(Transform parent, string value, float x, float y, float width, int size)
        {
            var label = PrototypePanelLayout.Text(parent, value, new Vector2(x,y), new Vector2(width,54), size);
            label.alignment = TextAlignmentOptions.Center;
            label.fontStyle = FontStyles.Bold;
            label.color = new Color32(255,245,227,255);
            return label;
        }

        private void CreateHome()
        {
            navigation = Panel(terminalContent, "Navigation", new Vector2(1160,48)).gameObject;
            ((RectTransform)navigation.transform).anchoredPosition = new Vector2(0,319);
            var frame = Art(terminalContent, TerminalArt.Design.Frame, 0, 0, 1160,610).transform;
            home = frame.gameObject;
            Art(frame, TerminalArt.Design.Logo,-466,204,180,180).transform.localScale = Vector3.one*.36f;
            Heading(frame,"Soda<color=#A2CD39>Factory</color>",-284,210,320,40);
            Heading(frame,"$",306,210,42,30).color = new Color32(33,46,64,255);
            wallet = Heading(frame,"",414,210,170,30);
            wallet.enableAutoSizing = true;
            wallet.fontSizeMin = 14;
            wallet.fontSizeMax = 30;
            string[] titles = {"Home","Bottles","Upgrades","Machines","Statistics","Progress","Tools","Close"};
            int[] pages = {6,0,5,1,2,3,4,-1};
            for(int i=0;i<titles.Length;i++)
            {
                int page = pages[i];
                void Select() { if(page < 0) terminal.Close(); else ShowCategory(page); }
                PrototypePanelLayout.Button(navigation.transform,titles[i],new Vector2((i-3.5f)*145,0),new Vector2(139,40),Select);
                if(i==0) continue;
                if(i>=4)
                {
                    PrototypePanelLayout.Button(frame,titles[i],new Vector2((i-5.5f)*220,-224),new Vector2(203,40),Select);
                    continue;
                }
                var card = Art(frame,TerminalArt.Design.Card,(i-2)*333,-30,300,302);
                card.name = titles[i];
                var button = card.gameObject.AddComponent<UnityEngine.UI.Button>();
                button.targetGraphic = card;
                var colors = button.colors;
                colors.normalColor = new Color(.89f,.92f,.96f);
                colors.highlightedColor = Color.white;
                button.colors = colors;
                button.onClick.AddListener(Select);
                Art(card.transform,(TerminalArt.Design)(i+1),0,23,210,190);
                Heading(card.transform,titles[i].ToUpperInvariant(),0,-102,280,30);
            }
            terminal.Opened += ShowHome;
            ShowHome();
        }

        public void ShowHome() => ShowCategory(6);
        private void OnDestroy() { if(terminal != null) terminal.Opened -= ShowHome; }

        private static bool VisibleOn(string item, int page)
        {
            if (item == "Balance") return page == 0 || page == 5;
            if (item == "TerminalTitle" || item == "CloseTerminal") return false;
            return item.Contains("Upgrade") || item == "Statistics" ? page == 5 : page == 0;
        }
    }
}
