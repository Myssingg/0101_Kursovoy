using System.Collections.ObjectModel;
using Microsoft.EntityFrameworkCore;
using MTOApp.Helpers;
using MTOApp.Models;

namespace MTOApp.ViewModels
{
    public class UsersViewModel : ObservableObject
    {
        private ObservableCollection<AppUser> _items = new();
        private AppUser? _selected;

        public ObservableCollection<AppUser> Items
        {
            get => _items;
            private set => SetField(ref _items, value);
        }

        public AppUser? Selected
        {
            get => _selected;
            set
            {
                if (SetField(ref _selected, value))
                {
                    OnPropertyChanged(nameof(HasSelection));
                }
            }
        }

        public bool HasSelection => Selected is not null;

        public void Load()
        {
            using var db = new MtoDbContext();

            var list = db.AppUsers
                .AsNoTracking()
                .Where(u => u.IsActive)
                .Include(u => u.Role)
                .Include(u => u.Employee)
                .OrderBy(u => u.Login)
                .ToList();

            Items = new ObservableCollection<AppUser>(list);
            Selected = null;
        }
    }
}
