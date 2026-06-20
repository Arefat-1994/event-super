// Path: SupermarketPOS/Model/Item.cs

using System.ComponentModel;

namespace SupermarketPOS.Model
{
    public class Item : INotifyPropertyChanged
    {
        // Fields for data input
        public string ItemName { get; set; }
        public decimal UnitPrice { get; set; }
        public int Quantity { get; set; }

        // Calculated Property (Read-Only)
        // Auto-calculates the line total
        public decimal TotalPrice => UnitPrice * Quantity;

        // INotifyPropertyChanged Boilerplate
        public event PropertyChangedEventHandler PropertyChanged;

        protected virtual void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}