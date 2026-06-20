// Path: SupermarketPOS/MainWindow.xaml.cs

using Microsoft.Win32;
using SupermarketPOS.Model;
using System.Collections.ObjectModel;
using System.Linq;
using System.Printing;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace SupermarketPOS
{
    public partial class MainWindow : Window
    {
        // Data Structure: ObservableCollection is essential for live UI updates
        private ObservableCollection<Item> ReceiptItems { get; set; }

        public MainWindow()
        {
            InitializeComponent();

            // Initialization: Set up data collection and binding
            ReceiptItems = new ObservableCollection<Item>();

            // CRITICAL STEP: Set the DataContext to the Window itself.
            // This allows XAML elements (like the DataGrid) to bind to properties
            // and fields declared public in THIS class (e.g., ReceiptDataGrid.ItemsSource).
            this.DataContext = this;

            // Explicitly set ItemsSource for the DataGrid
            ReceiptDataGrid.ItemsSource = ReceiptItems;

            // Trigger total calculation whenever the collection changes
            ReceiptItems.CollectionChanged += (s, e) => CalculateGrandTotal();
        }

        /// <summary>
        /// Handles the "Add Item" button click, validates inputs, and updates the receipt list.
        /// </summary>
        private void AddItemButton_Click(object sender, RoutedEventArgs e)
        {
            // 1. INPUT VALIDATION & PARSING
            if (string.IsNullOrWhiteSpace(ItemNameInput.Text) ||
                !decimal.TryParse(PriceInput.Text, out decimal price) ||
                !int.TryParse(QuantityInput.Text, out int quantity) ||
                price <= 0 || quantity <= 0)
            {
                MessageBox.Show("Please ensure Item Name is not empty and Price/Quantity are valid positive numbers.",
                                "Validation Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // 2. CREATE AND ADD MODEL
            var newItem = new Item
            {
                ItemName = ItemNameInput.Text,
                UnitPrice = price,
                Quantity = quantity
            };

            ReceiptItems.Add(newItem); // ObservableCollection updates the DataGrid automatically

            // 3. CLEAN UP & UX
            ItemNameInput.Clear();
            PriceInput.Clear();
            QuantityInput.Text = "1"; // Reset quantity default
            ItemNameInput.Focus();
        }

        /// <summary>
        /// Calculates the sum of all item totals and updates the Grand Total display TextBlock.
        /// </summary>
        private void CalculateGrandTotal()
        {
            // LINQ: Calculate the sum efficiently
            decimal grandTotal = ReceiptItems.Sum(item => item.TotalPrice);

            // Update the TextBlock named GrandTotalDisplay
            GrandTotalDisplay.Text = grandTotal.ToString("C2");
        }

        /// <summary>
        /// Event handler to restrict input in TextBoxes to only numbers (and one decimal point for price).
        /// </summary>
        private void NumberValidationTextBox(object sender, TextCompositionEventArgs e)
        {
            // Allows only digits
            if (e.Text.Any(char.IsDigit))
            {
                e.Handled = false;
            }
            // Allows a single decimal point only in the PriceInput box
            else if (e.Text == "." && sender is TextBox tb && tb.Name == nameof(PriceInput) && !tb.Text.Contains("."))
            {
                e.Handled = false;
            }
            else
            {
                e.Handled = true; // Block all other characters
            }
        }


        private void SavePdf_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // Let the user pick a destination PDF file
                SaveFileDialog dialog = new SaveFileDialog
                {
                    Filter = "PDF Files (*.pdf)|*.pdf",
                    FileName = $"Receipt_{DateTime.Now:yyyyMMdd_HHmm}.pdf"
                };

                if (dialog.ShowDialog() != true)
                    return;

                string pdfPath = dialog.FileName;

                // Configure PrintDialog
                PrintDialog printDialog = new PrintDialog();

                // Force the Microsoft PDF printer
                LocalPrintServer localPrintServer = new LocalPrintServer();
                PrintQueueCollection printQueues = localPrintServer.GetPrintQueues();

                PrintQueue pdfPrinter = printQueues
                    .FirstOrDefault(q => q.Name.Contains("Microsoft Print to PDF"));

                if (pdfPrinter == null)
                {
                    MessageBox.Show("Microsoft Print to PDF printer not found. Enable it in Windows Features.");
                    return;
                }

                printDialog.PrintQueue = pdfPrinter;

                // Force output PDF file automatically
                var printTicket = printDialog.PrintTicket;
                printTicket.PageOrientation = PageOrientation.Portrait;

                // The user UI element to print — recommended: create a dedicated container
                FrameworkElement printArea = this;  // or ReceiptDataGrid / MainGrid

                // Make sure layout is measured and arranged
                printArea.Measure(new Size(printDialog.PrintableAreaWidth, printDialog.PrintableAreaHeight));
                printArea.Arrange(new Rect(new Point(0, 0),
                              new Size(printDialog.PrintableAreaWidth, printDialog.PrintableAreaHeight)));

                // Redirect PDF to file path
                //pdfPrinter.DefaultPrintTicket.Out = pdfPath;

                // Print using XPS writer
                printDialog.PrintVisual(printArea, "Receipt Export");

                MessageBox.Show("PDF saved successfully:\n" + pdfPath, "Success",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error saving PDF:\n" + ex.Message);
            }
        }


        private void GenerateReceipt_Click(object sender, RoutedEventArgs e)
        {
            FrameworkElement receiptVisual = BuildPosReceiptVisual();

            SaveReceiptToPdf(receiptVisual);
        }

        private void SaveReceiptToPdf(FrameworkElement visual)
        {
            try
            {
                SaveFileDialog dialog = new SaveFileDialog
                {
                    Filter = "PDF Files (*.pdf)|*.pdf",
                    FileName = $"POS_Receipt_{DateTime.Now:yyyyMMdd_HHmm}.pdf"
                };

                if (dialog.ShowDialog() != true)
                    return;

                string pdfPath = dialog.FileName;

                PrintDialog pd = new PrintDialog();

                // Find "Microsoft Print to PDF"
                LocalPrintServer server = new LocalPrintServer();
                var printer = server.GetPrintQueues()
                    .FirstOrDefault(q => q.Name.Contains("Microsoft Print to PDF"));

                if (printer == null)
                {
                    MessageBox.Show("Microsoft Print to PDF not found.");
                    return;
                }

                pd.PrintQueue = printer;

                // Layout measure & arrange
                visual.Measure(new Size(pd.PrintableAreaWidth, pd.PrintableAreaHeight));
                visual.Arrange(new Rect(new Point(0, 0),
                             new Size(pd.PrintableAreaWidth, pd.PrintableAreaHeight)));

                // Output file path
                //printer.DefaultPrintTicket.OutputFileName = pdfPath;

                pd.PrintVisual(visual, "POS Receipt Output");

                MessageBox.Show("Receipt PDF generated:\n" + pdfPath);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error: " + ex.Message);
            }
        }


        private FrameworkElement BuildPosReceiptVisual()
        {
            // Root container
            StackPanel panel = new StackPanel
            {
                Margin = new Thickness(10),
                Width = 280
            };

            // Store Header
            panel.Children.Add(new TextBlock
            {
                Text = "ሚኒ ሱፐርማርኬት",
                FontSize = 20,
                FontWeight = FontWeights.Bold,
                TextAlignment = TextAlignment.Center
            });

            panel.Children.Add(new TextBlock
            {
                Text="የተቀባይ ስም(Receipt)",
                Text = "ተቀባይ ደረሰኝ (Receipt)",
                FontWeight = FontWeights.SemiBold,
                TextAlignment = TextAlignment.Center
            });
           

            panel.Children.Add(new TextBlock
            {
                Text = $"ቀን፦ {DateTime.Now:yyyy-MM-dd  HH:mm}",
                Margin = new Thickness(0, 10, 0, 0)
            });

            panel.Children.Add(new Separator());

            double total = 0;
            // Items Table
            foreach (var item in ReceiptDataGrid.Items)
            {
                if (item is Item r)
                {
                    StackPanel row = new StackPanel { Orientation = Orientation.Horizontal };

                    total = total + (double)r.TotalPrice;

                    row.Children.Add(new TextBlock
                    {
                        Text = r.ItemName,
                        Width = 120
                    });

                    row.Children.Add(new TextBlock
                    {
                        Text = $"{r.Quantity} x {r.UnitPrice:C2}",
                        Width = 100
                    });

                    row.Children.Add(new TextBlock
                    {
                        Text = r.TotalPrice.ToString("C2"),
                        Width = 60,
                        TextAlignment = TextAlignment.Right
                    });

                    panel.Children.Add(row);
                }
            }

            panel.Children.Add(new Separator());

            // Total calculations
            double subtotal = total;
            double vat = subtotal * 0.15;          // 15% VAT
            double service = subtotal * 0.05;      // 5% Service charge
            double grandTotal = subtotal + vat + service;

            panel.Children.Add(new TextBlock
            {
                Text = $"Subtotal: {subtotal:C2}"
            });

            panel.Children.Add(new TextBlock
            {
                Text = $"VAT (15%): {vat:C2}"
            });

            panel.Children.Add(new TextBlock
            {
                Text = $"Service Charge (5%): {service:C2}"
            });

            panel.Children.Add(new TextBlock
            {
                Text = $"Total: {grandTotal:C2}",
                FontSize = 16,
                FontWeight = FontWeights.Bold,
                Margin = new Thickness(0, 10, 0, 0)
            });

            panel.Children.Add(new Separator());

            panel.Children.Add(new TextBlock
            {
                Text = "*** እንኳን ደህና መጣችሁ ***",
                TextAlignment = TextAlignment.Center
            });

            return panel;
        }




    }
}