using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static PopAndProfit.SodaUI;
using static PopAndProfit.SodaHudGraphic;

namespace PopAndProfit
{
    public sealed partial class TerminalAutomationPanel
    {
        private static readonly ContainerType[] Products = { ContainerType.Bottle, ContainerType.TinCan, ContainerType.Glass };
        private readonly TMP_Text[] stockLabels = new TMP_Text[3], contractLabels = new TMP_Text[3];
        private readonly TMP_Text[,] details = new TMP_Text[3,3];
        private readonly Button[] purchases = new Button[3], contracts = new Button[3];
        private TMP_Text supplierMessage, delivery;
        private Button advanceButton, singles, crates;
        private bool packed;

        private void CreateSuppliers()
        {
            var page = pages[0];
            delivery = Left(page,"", -143,216,608,13,Muted,50);
            singles = Action(page,"Штучно",330,216,73,34,()=>SetPack(false));
            crates = Action(page,"Ящиками",407,216,82,34,()=>SetPack(true));
            crates.gameObject.SetActive(economy.Rules.V3);
            string[] names = {"Пластикова пляшка", "Алюмінієва банка", "Скляна пляшка"};
            string[] tags = {"PET","ALU","GLASS"};
            string[] fields = {"Кількість","Переробка","Маржа тари"};
            int total = economy.Rules.V3 ? 3 : 2;
            for (int i=0;i<total;i++)
            {
                int index = i;
                var type = Products[i];
                var card = Surface(page,names[i],(i-(total-1)*.5f)*303,-3,288,364,Card,17);
                Left(card,tags[i],-88,157,78,11,Amber);
                stockLabels[i] = Label(card,"",51,157,150,30,12,Muted,TextAlignmentOptions.Right);
                Icon(card,(TerminalArt.Design)((int)TerminalArt.Design.Plastic+i),0,146).rectTransform.anchoredPosition = new Vector2(0,68);
                Left(card,names[i],0,-28,254,17,Color.white);
                for (int j=0;j<3;j++)
                {
                    Left(card,fields[j],-61,-55-j*26,132,13,Muted);
                    details[i,j] = Label(card,"",71,-55-j*26,112,26,13,Color.white,TextAlignmentOptions.Right);
                }
                purchases[i] = Action(card,"Купити",0,-145,254,40,()=>Order(index),Mint);
                var contract = Surface(pages[7],names[i],0,191-i*95,894,82,Card);
                Left(contract,i==2 ? "Скло" : i==1 ? "Банка" : "Пластик",-156,13,548,17,Color.white);
                contractLabels[i] = Left(contract,"",-156,-14,548,13,Muted);
                contracts[i] = Action(contract,"Укласти",361,0,140,40,()=>{
                    economy.BuyContract(type);
                    supplierMessage.text = economy.Feedback;
                    Refresh();
                },Mint);
            }
            Left(page,"Маржа враховує закупівлю й переробку. Виграші за кодами надходять окремо.",0,-205,894,12,Muted);
            supplierMessage = Left(pages[7],"",0,-134,874,17,Muted,56);
            advanceButton = Action(pages[7],"Позичити $1 до наступної переробки",0,-206,388,44,()=>{
                economy.TryAdvance();
                supplierMessage.text = economy.Feedback;
                Refresh();
            });
            SetPack(false);
        }

        private void SetPack(bool value)
        {
            packed = value;
            Paint(singles,packed ? Soft : Amber);
            Paint(crates,packed ? Amber : Soft);
            delivery.text = "Доставка на склад одразу після оплати";
            RefreshSuppliers();
        }

        private void Order(int index)
        {
            var type = Products[index];
            if (!economy.IsUnlocked(type)) { ShowCategory(7); return; }
            if (packed)
            {
                economy.Stock.TryBuyCrate(economy,type,out string message);
                delivery.text = message;
            }
            else
            {
                economy.BuyContainer(type);
                delivery.text = economy.Feedback;
            }
            Refresh();
        }

        private void RefreshSuppliers()
        {
            if (currentPage != 0 && currentPage != 7) return;
            advanceButton.gameObject.SetActive(economy.Rules.V3 && economy.CanAdvance);
            for (int i=0;i<(economy.Rules.V3 ? 3 : 2);i++)
            {
                var type = Products[i];
                bool active = economy.IsUnlocked(type);
                int count = packed ? economy.Rules.CrateSize(type) : 1;
                decimal price = economy.Rules.GetPurchasePrice(type)*count;
                decimal refund = economy.Rules.GetRecycleValue(type)*count;
                stockLabels[i].text = $"На складі · {economy.Stock.SupplyCount(type)}";
                details[i,0].text = $"× {count}";
                details[i,1].text = Money.Format(refund);
                details[i,2].text = (refund >= price ? "+" : "") + Money.Format(refund-price);
                purchases[i].GetComponentInChildren<TMP_Text>(true).text = active ? "Купити · "+Money.Format(price) : "До контракту →";
                Paint(purchases[i],active ? Mint : Soft);
                int required = economy.Rules.RequiredOpenings(type);
                int opened = Mathf.Min(economy.Statistics.OpenedBottles,required);
                contractLabels[i].text = active ? "Доступно для замовлення" : $"Відкрито {opened} / {required} · {Money.Format(economy.Rules.ContractFee(type))}";
                contracts[i].GetComponentInChildren<TMP_Text>(true).text = active ? "✓ Активний" : "Укласти";
                Paint(contracts[i],active ? Card : Mint);
                contracts[i].interactable = !active && opened >= required;
            }
        }

    }
}
