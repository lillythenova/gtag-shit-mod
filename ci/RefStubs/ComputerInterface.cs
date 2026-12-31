// Pure signature-only reference stub for DecalFree's ComputerInterface (v2.x).
// Used when ComputerInterface.BepInEx.dll is not present locally (e.g. headless CI builds).
using System;
using System.Reflection;

[assembly: AssemblyVersion("1.0.0.0")]

namespace ComputerInterface.Enumerations
{
    public enum EKeyboardButton
    {
        NUM0 = 0,
        NUM1 = 1,
        NUM2 = 2,
        NUM3 = 3,
        NUM4 = 4,
        NUM5 = 5,
        NUM6 = 6,
        NUM7 = 7,
        NUM8 = 8,
        NUM9 = 9,
        Q = 10,
        W = 11,
        E = 12,
        R = 13,
        T = 14,
        Y = 15,
        U = 16,
        I = 17,
        O = 18,
        P = 19,
        A = 20,
        S = 21,
        D = 22,
        F = 23,
        G = 24,
        H = 25,
        J = 26,
        K = 27,
        L = 28,
        Z = 29,
        X = 30,
        C = 31,
        V = 32,
        B = 33,
        N = 34,
        M = 35,
        Messages = 36,
        None = 37,
        Delete = 38,
        Enter = 39,
        Option1 = 40,
        Option2 = 41,
        Option3 = 42,
        Option4 = 43,
        Left = 44,
        Right = 45,
        Down = 46,
        Up = 47,
        Space = 48,
        Back = 49
    }
}

namespace ComputerInterface.Interfaces
{
    public interface IComputerViewEntry
    {
        string EntryName { get; }
        Type EntryComputerView { get; }
    }
}

namespace ComputerInterface.Models
{
    public abstract class ComputerView
    {
        public string Text { get; private set; }
        public Type CallerComputerView { get; set; }

        protected ComputerView() { }

        public virtual void OnViewShown(object[] args) { }
        protected abstract string GetViewText();
        public virtual void OnButtonPressed(ComputerInterface.Enumerations.EKeyboardButton button) { }

        public void ReturnToPreviousView() { }
        public void ReturnToMainMenu() { }
        public void UpdateViewScreen() { }
    }
}
