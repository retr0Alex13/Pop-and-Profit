using System;
using UnityEngine;

namespace PopAndProfit
{
    // Serialized identifiers. Append new tracks without renumbering existing entries.
    public enum UpgradeId
    {
        OpenerSpeed = 1, ScannerSpeed = 2, HopperCapacity = 3, HopperSpeed = 4,
        RecyclerSpeed = 5, RecyclerCapacity = 6, BeltSpeed = 7, SupplierBatch = 8,
        SupplierSpeed = 9, SupplierCapacity = 10, Aluminum = 11, Glass = 12
    }

    [Serializable]
    public sealed class UpgradeDefinition
    {
        [SerializeField, HideInInspector] private UpgradeId id;
        [SerializeField, HideInInspector] private EquipmentKind kind;
        [SerializeField] private string name;
        [SerializeField] private string description;
        [SerializeField, HideInInspector] private string unit;
        [SerializeField] private float[] values;
        [SerializeField, Min(1)] private int[] prices;

        public UpgradeId Id => id;
        public EquipmentKind Kind => kind;
        public string Name => name;
        public string Description => description;
        public string Unit => unit;
        public bool IsModule => id == UpgradeId.Aluminum || id == UpgradeId.Glass;
        public int MaxLevel => values.Length - (IsModule ? 1 : 0);
        internal int Start => IsModule ? 0 : 1;
        internal float ValueAt(int level) => values[level - Start];
        internal int PriceAt(int level) => level >= MaxLevel || level - Start >= prices.Length ? 0 : prices[level - Start];

        private UpgradeDefinition(UpgradeId identifier, EquipmentKind equipment, string label, string detail,
            string suffix, float[] settings, params int[] costs)
        {
            id = identifier;
            kind = equipment;
            name = label;
            description = detail;
            unit = suffix;
            values = settings;
            prices = costs;
        }

        internal static UpgradeDefinition[] Defaults() => new UpgradeDefinition[]
        {
            new(UpgradeId.OpenerSpeed, EquipmentKind.Opener, "Відкривання",
                "Швидше відкривання тари.", "с", new float[] {3, 2, 1, .5f}, 300, 750, 2000),
            new(UpgradeId.ScannerSpeed, EquipmentKind.Scanner, "Сканування",
                "Швидше зчитування кодів.", "с", new float[] {2, 1.5f, 1, .5f}, 350, 800, 2200),
            new(UpgradeId.HopperCapacity, EquipmentKind.Hopper, "Місткість",
                "Більше місця для закритих напоїв.", "", new float[] {20, 40, 80, 160}, 150, 400, 1000),
            new(UpgradeId.HopperSpeed, EquipmentKind.Hopper, "Видача з бункера",
                "Коротший інтервал між видачами.", "с", new float[] {2, 1.5f, 1, .5f}, 200, 500, 1200),
            new(UpgradeId.RecyclerSpeed, EquipmentKind.Recycler, "Переробка",
                "Швидша переробка тари.", "с", new float[] {3, 2, 1, .5f}, 300, 750, 2000),
            new(UpgradeId.RecyclerCapacity, EquipmentKind.Recycler, "Місткість",
                "Довша черга на переробку.", "", new float[] {5, 10, 20, 40}, 150, 400, 1000),
            new(UpgradeId.BeltSpeed, EquipmentKind.Conveyor, "Конвеєр",
                "Швидший рух на прямих і поворотах.", "м/с", new float[] {.6f, 1, 1.5f, 2}, 200, 500, 1500),
            new(UpgradeId.SupplierBatch, EquipmentKind.AutoSupplier, "Розмір замовлення",
                "Більше одиниць у замовленні.", "", new float[] {6, 12, 18, 24}, 250, 600, 1500),
            new(UpgradeId.SupplierSpeed, EquipmentKind.AutoSupplier, "Постачання",
                "Коротший інтервал між замовленнями.", "с", new float[] {10, 8, 6, 4}, 300, 750, 2000),
            new(UpgradeId.SupplierCapacity, EquipmentKind.AutoSupplier, "Місткість постачальника",
                "Більше місця для замовлень.", "", new float[] {24, 48, 96, 192}, 200, 500, 1200),
            new(UpgradeId.Aluminum, EquipmentKind.Opener, "Модуль банок",
                "Усі відкривачі можуть обробляти банки.", "", new float[] {0, 1}, 250),
            new(UpgradeId.Glass, EquipmentKind.Opener, "Модуль скла",
                "Усі відкривачі можуть обробляти скло.", "", new float[] {0, 1}, 750)
        };
    }
}
