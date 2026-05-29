using System;
using System.Collections.ObjectModel;
using System.Windows;
using Npgsql;

namespace MaterialsAppWPF
{
    public partial class SuppliersForm : Window
    {
        string connectionString;
        int materialId;

        public ObservableCollection<Supplier> Suppliers { get; set; }

        public SuppliersForm(string connString, int id, string materialName)
        {
            InitializeComponent();
            connectionString = connString;
            materialId = id;
            tbMaterialName.Text = $"Поставщики материала: {materialName}";
            Suppliers = new ObservableCollection<Supplier>();
            dgSuppliers.ItemsSource = Suppliers;
            LoadSuppliers();
        }

        private void LoadSuppliers()
        {
            try
            {
                using (NpgsqlConnection conn = new NpgsqlConnection(connectionString))
                {
                    conn.Open();
                    string sql = @"
                        SELECT s.name, s.type, s.rating, s.start_date, s.inn
                        FROM Suppliers s
                        JOIN MaterialSuppliers ms ON ms.supplier_id = s.id
                        WHERE ms.material_id = @materialId
                        ORDER BY s.name";

                    NpgsqlCommand cmd = new NpgsqlCommand(sql, conn);
                    cmd.Parameters.AddWithValue("@materialId", materialId);
                    NpgsqlDataReader reader = cmd.ExecuteReader();

                    while (reader.Read())
                    {
                        Suppliers.Add(new Supplier
                        {
                            Name = reader.GetString(0),
                            Type = reader.IsDBNull(1) ? "" : reader.GetString(1),
                            Rating = reader.IsDBNull(2) ? 0 : reader.GetInt32(2),
                            StartDate = reader.IsDBNull(3) ? DateTime.MinValue : reader.GetDateTime(3),
                            Inn = reader.IsDBNull(4) ? "" : reader.GetString(4)
                        });
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки поставщиков: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnClose_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }

    public class Supplier
    {
        public string Name { get; set; }
        public string Type { get; set; }
        public int Rating { get; set; }
        public DateTime StartDate { get; set; }
        public string Inn { get; set; }
    }
}