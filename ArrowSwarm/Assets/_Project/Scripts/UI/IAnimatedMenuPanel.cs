namespace ArrowSwarm.UI
{
    using System;

    /// <summary>A main-menu sub panel that plays the shared pop-in/pop-out (MainMenuUI drives it).</summary>
    public interface IAnimatedMenuPanel
    {
        /// <summary>Activates the panel and plays its entrance.</summary>
        void Show();

        /// <summary>Plays the exit, then deactivates and calls back; false when nothing was started.</summary>
        bool CloseAnimated(Action onClosed);
    }
}
