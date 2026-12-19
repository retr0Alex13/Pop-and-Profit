using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static PopAndProfit.SodaUI;
using static PopAndProfit.SodaHudGraphic;

namespace PopAndProfit
{
    public sealed partial class TerminalAutomationPanel
    {
        private const int CodesPage = 6;
        private const int CampaignPage = 10;
        private const int FactoryPage = 11;
        private static readonly string[] Titles = { "Пляшки", "Обладнання", "Статистика", "Прогрес", "Інструменти", "Покращення", "Коди", "Постачальники", "Покращення", "Будівельний інвентар", "Кампанія", "Фабрика" };
        private readonly RectTransform[] pages = new RectTransform[Titles.Length];
        private readonly Button[] links = new Button[Titles.Length];
        private TMP_Text wallet, heading;
        private Button codesShortcut;
        private int currentPage;

        private void CreateHome()
        {
            foreach (Transform child in terminalContent) child.gameObject.SetActive(false);
            foreach (var graphic in terminalContent.GetComponents<Graphic>()) graphic.enabled = false;
            if (terminalContent.parent.TryGetComponent(out Image shade)) shade.color = new Color32(6,19,38,170);
            terminalContent.sizeDelta = new Vector2(1162,648);
            Surface(terminalContent, "Border",0,0,1165,651,new Color32(98,112,132,255),23);
            Surface(terminalContent, "Desktop",0,0,1162,648,Base,22);
            Surface(terminalContent, "Sidebar",-476,0,210,648,Rail,22);
            Surface(terminalContent, "Top bar",0,287,1162,74,Rail,22);
            Surface(terminalContent, "Separator",0,249,1156,1,Soft);
            var badge = Surface(terminalContent,"Cap",-538,287,40,40,Amber,21);
            Icon(badge,TerminalArt.Design.Bolt,0,21).color = Rail;
            Left(terminalContent,"SodaOS",-425,287,164,20,Color.white).font = Face(800);
            codesShortcut = Action(terminalContent,"Коди",274,287,78,34,()=>ShowCategory(CodesPage));
            Icon(codesShortcut.transform,TerminalArt.Design.Code,-21,18);
            codesShortcut.GetComponentInChildren<TMP_Text>(true).rectTransform.anchoredPosition = new Vector2(10,0);
            Icon(terminalContent,TerminalArt.Design.Cash,340,28).rectTransform.anchoredPosition = new Vector2(340,287);
            wallet = Label(terminalContent,"",422,287,140,44,18,Mint,TextAlignmentOptions.Right);
            wallet.font = Face(800);
            Action(terminalContent,"Esc   ×",527,287,62,34,terminal.Close);
            Left(terminalContent,"Т Е Р М І Н А Л",-471,217,152,10,Muted);
            int[] order = {CodesPage,0,8,1,4,FactoryPage,2,3,7,CampaignPage};
            TerminalArt.Design[] icons = { TerminalArt.Design.Code, TerminalArt.Design.Drink, TerminalArt.Design.Improve,
                TerminalArt.Design.Factory, TerminalArt.Design.ScanTool, TerminalArt.Design.Factory, TerminalArt.Design.Chart,
                TerminalArt.Design.Check, TerminalArt.Design.Package, TerminalArt.Design.Bolt };
            int row = 0;
            for (int i=0;i<order.Length;i++)
            {
                int id = order[i];
                if (id == 7 && !economy.Rules.V3) continue;
                if (id == CampaignPage && !economy.Stock.Ledger.CampaignEnabled) continue;
                var button = links[id] = Action(terminalContent,Titles[id],-476,181-42*row++,182,36,()=>ShowCategory(id),Rail);
                Icon(button.transform,icons[i],-68,19);
                Style(button.GetComponentInChildren<TMP_Text>(true),18,0,136,38,14,Color.white,TextAlignmentOptions.Left);
            }
            Left(terminalContent,"POP & PROFIT · V4",-475,-235,156,12,Muted,36);
            var back = Action(terminalContent,"До складу",-476,-284,182,40,terminal.Close,Rail);
            Icon(back.transform,TerminalArt.Design.Home,-68,19).color = Muted;
            Style(back.GetComponentInChildren<TMP_Text>(true),18,0,136,38,14,Muted,TextAlignmentOptions.Left);
            heading = Left(terminalContent,"",105,201,890,31,Color.white,54);
            heading.font = Face(700);
            for (int i=0;i<pages.Length;i++)
                pages[i] = Surface(terminalContent,Titles[i]+" view",105,-65,906,490,Base);
        }

        internal const int BuildPage = 9;

        public void ShowHome() => ShowCategory(CodesPage);
        private void OnDestroy() { if (terminal != null) terminal.Opened -= ShowHome; }

        public void ShowCategory(int category)
        {
            if (category < 0 || category >= pages.Length || category == 7 && !economy.Rules.V3) return;
            currentPage = category;
            if (category == FactoryPage) nextFactoryRefresh = 0f;
            heading.text = Titles[category];
            for (int i=0;i<pages.Length;i++)
            {
                pages[i].gameObject.SetActive(i == category);
                if (links[i] != null) Paint(links[i], i == category || i == 8 && category == 5 ? Amber : Rail);
            }
            Paint(codesShortcut, category == CodesPage ? Amber : Soft);
            ShowUpgradePages(category);
            Refresh();
            if (category == CodesPage && terminal.IsOpen) terminal.FocusCodes();
        }
    }
}
