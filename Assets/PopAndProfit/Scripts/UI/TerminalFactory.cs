using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static PopAndProfit.SodaHudGraphic;
using static PopAndProfit.SodaUI;

namespace PopAndProfit
{
    public sealed partial class TerminalAutomationPanel
    {
        private sealed class FactoryRow
        {
            internal RectTransform Card;
            internal TMP_Text Name, Status, Ports;
            internal EquipmentInstance Equipment;
        }

        private const float FACTORY_ROW_STEP = 79f;
        private readonly List<FactoryRow> factoryRows = new();
        private RectTransform factoryList;
        private TMP_Text factoryProduction, factoryCashFlow, factoryInvestments, factoryCount, factoryEmpty;
        private MachineManagementPanel factoryManagement;
        private float nextFactoryRefresh;

        private void CreateFactoryPage()
        {
            factoryManagement = FindAnyObjectByType<MachineManagementPanel>();
            var production = Surface(pages[FactoryPage], "Фактичне виробництво", 0, 190, 894, 86, Card);
            Left(production, "ФАКТИЧНИЙ ТЕМП · ОСТАННІ 60 СЕКУНД", 0, 25, 846, 13, Amber);
            factoryProduction = Left(production, "", 0, -10, 846, 18, Color.white);

            var finances = Surface(pages[FactoryPage], "Грошовий потік", 0, 87, 894, 108, Card);
            factoryCashFlow = Left(finances, "", 0, 17, 846, 15, Color.white, 42);
            factoryInvestments = Left(finances, "", 0, -28, 846, 14, Muted, 42);
            factoryCount = Left(pages[FactoryPage], "", 0, 12, 846, 15, Color.white);
            factoryEmpty = Left(pages[FactoryPage], "Обладнання ще не встановлено. Придбай машину в «Обладнанні» й натисни B.",
                0, -60, 846, 16, Muted, 48);

            var viewport = Surface(pages[FactoryPage], "Список обладнання", 0, -124, 900, 228, Base);
            viewport.GetComponent<SodaHudGraphic>().raycastTarget = true;
            viewport.gameObject.AddComponent<RectMask2D>();
            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            factoryList = Surface(viewport, "Встановлене обладнання", 0, 0, 894, 228, Base);
            factoryList.anchorMin = factoryList.anchorMax = factoryList.pivot = new Vector2(.5f, 1);
            factoryList.anchoredPosition = Vector2.zero;
            scroll.content = factoryList;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 40;
            factoryEmpty.transform.SetAsLastSibling();
        }

        private void RefreshFactoryPage()
        {
            if (Time.unscaledTime < nextFactoryRefresh) return;
            nextFactoryRefresh = Time.unscaledTime + 1f;
            var stats = economy.Statistics;
            factoryProduction.text = $"Відкрито {stats.BottlesOpenedPerMinute}  ·  Прийнято кодів {stats.CodesScannedPerMinute}  ·  Перероблено {stats.RecycledPerMinute}";
            factoryCashFlow.text = $"Виграші {Money.Format(stats.CodeIncomePerMinute)}  ·  Переробка {Money.Format(stats.RefundsPerMinute)}  ·  Закупівлі {Money.Format(stats.SupplyCostPerMinute)}\n" +
                $"Операційний потік  {Money.Format(stats.OperatingCashFlow)}";
            factoryInvestments.text = $"Окремо за 60 с  ·  Досягнення +{Money.Format(stats.MilestoneRewardsPerMinute)}  ·  " +
                $"Обладнання {Money.Format(stats.EquipmentCostPerMinute)}  ·  Покращення {Money.Format(stats.UpgradeCostPerMinute)}";

            var equipment = FindObjectsByType<EquipmentInstance>();
            Array.Sort(equipment, (left, right) => string.CompareOrdinal(left.InstanceId, right.InstanceId));
            int shown = 0;
            int operating = 0;
            int processing = 0;
            foreach (var instance in equipment)
            {
                var machine = instance.GetComponent<IMachineStatus>();
                if (machine == null) continue;
                if (instance.IsOperational)
                {
                    operating++;
                    if (machine.Status == MachineStatus.Working) processing++;
                }
                RefreshFactoryRow(shown++, instance, machine);
            }
            for (int i = shown; i < factoryRows.Count; i++)
            {
                factoryRows[i].Equipment = null;
                factoryRows[i].Card.gameObject.SetActive(false);
            }
            factoryList.sizeDelta = new Vector2(894, Mathf.Max(228, shown * FACTORY_ROW_STEP));
            factoryCount.text = $"Встановлено {shown}  ·  Увімкнено {operating}  ·  Обробляють тару {processing}";
            factoryEmpty.gameObject.SetActive(shown == 0);
        }

        private void RefreshFactoryRow(int index, EquipmentInstance equipment, IMachineStatus machine)
        {
            if (index == factoryRows.Count) AddFactoryRow(index);
            var row = factoryRows[index];
            row.Equipment = equipment;
            row.Card.gameObject.SetActive(true);
            row.Name.text = equipment.Definition != null ? equipment.Definition.DisplayName : equipment.name;
            row.Status.color = equipment.IsOperational && machine.Status == MachineStatus.Working ? Mint : Muted;
            string reason = machine switch
            {
                AutoSupplier supplier => supplier.Reason,
                BottleHopper hopper when hopper.BlockReason != null => hopper.BlockReason,
                _ => MachineManagementPanel.StatusLabel(machine.Status)
            };
            row.Status.text = equipment.IsOperational ? reason : "Вимкнено";
            row.Ports.text = MachineManagementPanel.Ports(machine);
        }

        private void AddFactoryRow(int index)
        {
            var card = Surface(factoryList, "Стан обладнання", 0, -36 - index * FACTORY_ROW_STEP, 894, 72, Card);
            card.anchorMin = card.anchorMax = new Vector2(.5f, 1);
            var row = new FactoryRow
            {
                Card = card,
                Name = Left(card, "", -242, 20, 376, 16, Color.white),
                Status = Left(card, "", -86, 0, 688, 13, Muted),
                Ports = Left(card, "", -86, -21, 688, 12, Muted)
            };
            if (factoryManagement != null)
            {
                Action(card, "Налаштування", 345, 0, 150, 36, () =>
                {
                    if (row.Equipment == null) return;
                    terminal.Close();
                    factoryManagement.Open(row.Equipment);
                });
            }
            factoryRows.Add(row);
        }
    }
}
