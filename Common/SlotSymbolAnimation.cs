namespace FH
{
    [System.Serializable]
    public class SlotSymbolAnimation : IPoolableObject
    {
        public bool isReleased { get; set; }
        public bool isPooled { get; set; }
        public SlotSymbolAnimation() { }

        /// <summary>
        /// Animates the slot symbol
        /// </summary>
        /// <param name="slotsymbol"></param>
        public virtual void Play<SLOTSYMBOL>(SLOTSYMBOL slotsymbol) where SLOTSYMBOL : SlotSymbolBase
        { }

        /// <summary>
        /// Stops slot symbol animation
        /// </summary>
        /// <param name="slotsymbol"></param>
        public virtual void Stop<SLOTSYMBOL>(SLOTSYMBOL slotsymbol) where SLOTSYMBOL : SlotSymbolBase
        { }

        public virtual void Release() { }

        /// <summary>
        /// Clears any outside references used by the object instance
        /// </summary>
        public virtual void ClearReferences() { }
    }
}
