using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows;
using System.Windows.Input;
using Npgsql;
using MaterialsCalculator;

namespace MaterialsAppWPF
{
    public partial class MainWindow : Window
    {
        string connectionString = "Host=localhost;Database=materials;Username=postgres;Password=admin";
        public ObservableCollection<Material> Materials { get; set; }

        private MaterialBatchCalculator batchCalculator;

        public MainWindow()
        {
            InitializeComponent();
            Materials = new ObservableCollection<Material>(); // Создаёт пустой список
            batchCalculator = new MaterialBatchCalculator(connectionString); // Создаёт калькулятор
            lbMaterials.ItemsSource = Materials; // Связывает список с ListBox
            LoadMaterials(); // Загружает данные из БД
        }

        private void LoadMaterials()
        {
            try
            {
                Materials.Clear();
                using (NpgsqlConnection conn = new NpgsqlConnection(connectionString))
                {
                    conn.Open();
                    string sql = @"
                        SELECT 
                            m.id,
                            m.name,
                            mt.name AS material_type,
                            m.price,
                            m.quantity_on_stock,
                            m.min_quantity,
                            m.quantity_per_pack,
                            m.unit
                        FROM Materials m
                        JOIN MaterialTypes mt ON mt.id = m.material_type_id
                        ORDER BY m.name";

                    NpgsqlCommand cmd = new NpgsqlCommand(sql, conn);
                    NpgsqlDataReader reader = cmd.ExecuteReader();

                    while (reader.Read())
                    {
                        var material = new Material
                        {
                            Id = reader.GetInt32(0),
                            Name = reader.GetString(1),
                            MaterialType = reader.GetString(2),
                            Price = reader.GetDecimal(3),
                            QuantityOnStock = reader.GetDecimal(4),
                            MinQuantity = reader.GetDecimal(5),
                            QuantityPerPack = reader.GetInt32(6),
                            Unit = reader.GetString(7)
                        };

                        material.BatchCost = batchCalculator.CalculateBatchCost(material.Id);

                        Materials.Add(material);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки данных: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnAdd_Click(object sender, RoutedEventArgs e)
        {
            MaterialForm materialForm = new MaterialForm(connectionString);
            if (materialForm.ShowDialog() == true)
            {
                LoadMaterials();
            }
        }

        private void BtnEdit_Click(object sender, RoutedEventArgs e)
        {
            if (lbMaterials.SelectedItem is Material selectedMaterial)
            {
                MaterialForm materialForm = new MaterialForm(connectionString, selectedMaterial.Id);
                if (materialForm.ShowDialog() == true)
                {
                    LoadMaterials();
                }
            }
            else
            {
                MessageBox.Show("Выберите материал для редактирования", "Внимание",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void BtnSuppliers_Click(object sender, RoutedEventArgs e)
        {
            if (lbMaterials.SelectedItem is Material selectedMaterial)
            {
                SuppliersForm suppliersForm = new SuppliersForm(connectionString, selectedMaterial.Id, selectedMaterial.Name);
                suppliersForm.ShowDialog();
            }
            else
            {
                MessageBox.Show("Выберите материал", "Внимание",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void LbMaterials_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (lbMaterials.SelectedItem is Material selectedMaterial)
            {
                MaterialForm materialForm = new MaterialForm(connectionString, selectedMaterial.Id);
                if (materialForm.ShowDialog() == true)
                {
                    LoadMaterials();
                }
            }
        }

        private void BtnRefresh_Click(object sender, RoutedEventArgs e)
        {
            LoadMaterials();
        }
    }

    public class Material : INotifyPropertyChanged
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string MaterialType { get; set; }
        public decimal Price { get; set; }
        public decimal QuantityOnStock { get; set; }
        public decimal MinQuantity { get; set; }
        public int QuantityPerPack { get; set; }
        public string Unit { get; set; }
        public decimal BatchCost { get; set; }

        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged(string name) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}