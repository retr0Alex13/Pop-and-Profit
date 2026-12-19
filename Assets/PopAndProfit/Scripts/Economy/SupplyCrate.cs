using System.Collections.Generic;
using UnityEngine;
using TMPro;

namespace PopAndProfit
{
    public sealed class SupplyCrate : MonoBehaviour, IPlayerInteractable
    {
        public static readonly Vector3 HalfSize = new Vector3(.34f, .18f, .21f);
        private readonly Stack<Bottle> items = new Stack<Bottle>();
        private BottleStock stock;
        private PlayerInventory inventory;
        private BoxCollider box;
        private readonly TextMeshPro[] labels = new TextMeshPro[2];
        public ContainerType Type { get; private set; }
        public int Count => items.Count;
        public string Contents => (Type == ContainerType.Bottle ? "Пластик" : Type == ContainerType.TinCan ? "Банка" : "Скло") + " x " + Count;
        public string Prompt => "Взяти напій  /  [F] Підняти ящик  /  " + Contents;

        internal void Fill(BottleStock source, PlayerInventory player, ContainerType type, int count, bool starter)
        {
            var contents = new Bottle[count];
            for (int i = 0; i < count; i++) contents[i] = source.CreateContainer(type, starter);
            Initialize(source, player, type, contents);
        }

        internal CrateSnapshot CaptureState(bool carried) => new CrateSnapshot
        {
            type = Type,
            carried = carried,
            position = transform.position,
            rotation = transform.rotation,
            contents = System.Array.ConvertAll(items.ToArray(), bottle => bottle.SaveCode)
        };

        internal static SupplyCrate Restore(CrateSnapshot state, BottleStock stock, PlayerInventory inventory, Dictionary<string, Bottle> bottles)
        {
            var crate = new GameObject("Supply crate").AddComponent<SupplyCrate>();
            crate.transform.SetPositionAndRotation(state.position, state.rotation);
            var contents = System.Array.ConvertAll(state.contents, code => bottles[code]);
            System.Array.Reverse(contents);
            crate.Initialize(stock, inventory, state.type, contents);
            stock.AdjustPacked(state.type, contents.Length);
            return crate;
        }

        private void Initialize(BottleStock source, PlayerInventory player, ContainerType type, Bottle[] contents)
        {
            stock = source;
            inventory = player;
            Type = type;
            box = gameObject.AddComponent<BoxCollider>();
            box.center = Vector3.up * HalfSize.y;
            box.size = HalfSize * 2;
            foreach (Bottle unit in contents)
            {
                unit.gameObject.SetActive(false);
                unit.transform.SetParent(transform, false);
                unit.transform.localPosition = Vector3.zero;
                items.Push(unit);
            }
            Part("Case", new Vector3(0,.17f,0), new Vector3(.64f,.32f,.39f), new Color(.045f,.18f,.23f));
            Color accent = type == ContainerType.Glass ? new Color(.23f,.76f,.55f) :
                type == ContainerType.TinCan ? new Color(.84f,.4f,.2f) : new Color(.2f,.69f,.83f);
            Part("Rim", new Vector3(0,.33f,0), new Vector3(.68f,.06f,.42f), accent);
            Part("Base", new Vector3(0,.03f,0), new Vector3(.68f,.06f,.42f), accent);
            for (int i = 0; i < labels.Length; i++)
            {
                var label = new GameObject("Contents").AddComponent<TextMeshPro>();
                label.font = SodaHudGraphic.Face();
                label.transform.SetParent(transform, false);
                label.transform.localPosition = new Vector3(0,.18f,i == 0 ? -.2f : .2f);
                label.transform.localRotation = Quaternion.Euler(0, i * 180, 0);
                label.rectTransform.sizeDelta = new Vector2(.61f, .19f);
                label.alignment = TextAlignmentOptions.Center;
                label.fontSize = .76f;
                labels[i] = label;
            }
            Refresh();
        }

        private void Part(string title, Vector3 position, Vector3 size, Color tint)
        {
            GameObject part = GameObject.CreatePrimitive(PrimitiveType.Cube);
            part.name = title;
            part.GetComponent<Collider>().enabled = false;
            part.transform.SetParent(transform, false);
            part.transform.localPosition = position;
            part.transform.localScale = size;
            var colors = new MaterialPropertyBlock();
            colors.SetColor("_BaseColor", tint);
            colors.SetColor("_Color", tint);
            var renderer = part.GetComponent<Renderer>();
            if (stock.CrateMaterial != null) renderer.sharedMaterial = stock.CrateMaterial;
            renderer.SetPropertyBlock(colors);
        }

        public void Interact()
        {
            if (Count > 0 && inventory.TryPickUp(items.Peek()))
            {
                items.Pop();
                stock.AdjustPacked(Type, -1);
                Refresh();
            }
        }

        public void Load(BottleHopper hopper)
        {
            while (Count > 0 && hopper.TryReceive(items.Peek()))
            {
                items.Pop();
                stock.AdjustPacked(Type, -1);
                stock.LoadedCrate = true;
            }
            Refresh();
        }

        private void Refresh()
        {
            if (Count == 0)
            {
                inventory.ReleaseCrate(this);
                gameObject.SetActive(false);
                Destroy(gameObject);
                return;
            }
            foreach (var label in labels) label.text = Contents;
        }

        public void Carry() => inventory.Carry(this);
        public void Attach(Transform view)
        {
            box.enabled = false;
            transform.SetParent(view, false);
            transform.localPosition = new Vector3(0,-.53f,.82f);
            transform.localRotation = Quaternion.identity;
        }

        public bool TryPlace(Camera view)
        {
            if (!Physics.Raycast(view.transform.position, view.transform.forward, out RaycastHit hit, 3f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || hit.normal.y < .95f) return false;
            Quaternion facing = Quaternion.Euler(0, view.transform.eulerAngles.y, 0);
            if (Physics.CheckBox(hit.point + Vector3.up * .2f, HalfSize, facing, ~0, QueryTriggerInteraction.Ignore)) return false;
            transform.SetParent(null, true);
            transform.SetPositionAndRotation(hit.point, facing);
            box.enabled = true;
            inventory.ReleaseCrate(this);
            return true;
        }
    }
}
