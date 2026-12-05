namespace UniGetUI.Pages.SettingsPages
{
    interface ISettingsPage
    {
        public bool CanGoBack { get; }
        public string ShortTitle { get; }

        public event EventHandler? RestartRequired
        {
            add { }
            remove { }
        }

        public event EventHandler<Type>? NavigationRequested
        {
            add { }
            remove { }
        }
    }
}
