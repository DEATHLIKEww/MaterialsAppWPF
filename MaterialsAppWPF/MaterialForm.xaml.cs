using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Windows;
using Npgsql;

namespace MaterialsAppWPF
{
    public partial class MaterialForm : Window
    {
        string connectionString;
        int? materialId = null;

        public MaterialForm(string connString, int? id = null)
        {
            InitializeComponent();
            connectionString = connString;
            materialId = id;
            LoadMaterialTypes();
            LoadAllSuppliers();
            Owner = Application.Current.MainWindow;

            if (materialId.HasValue)
            {
                Title = "Редактирование материала";
                LoadMaterialData();
                LoadSelectedSuppliers();
            }
            else
            {
                Title = "Добавление материала";
            }
        }

        private void LoadMaterialTypes()
        {
            try
            {
                using (NpgsqlConnection conn = new NpgsqlConnection(connectionString))
                {
                    conn.Open();
                    string sql = "SELECT id, name FROM MaterialTypes ORDER BY name";
                    NpgsqlCommand cmd = new NpgsqlCommand(sql, conn);
                    NpgsqlDataReader reader = cmd.ExecuteReader();

                    DataTable dt = new DataTable();
                    dt.Load(reader);
                    cmbMaterialType.ItemsSource = dt.DefaultView;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки типов: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadAllSuppliers()
        {
            try
            {
                using (NpgsqlConnection conn = new NpgsqlConnection(connectionString))
                {
                    conn.Open();
                    string sql = "SELECT id, name FROM Suppliers ORDER BY name";
                    NpgsqlCommand cmd = new NpgsqlCommand(sql, conn);
                    NpgsqlDataReader reader = cmd.ExecuteReader();

                    DataTable dt = new DataTable();
                    dt.Load(reader);
                    lbSuppliers.ItemsSource = dt.DefaultView;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки поставщиков: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadMaterialData()
        {
            try
            {
                using (NpgsqlConnection conn = new NpgsqlConnection(connectionString))
                {
                    conn.Open();
                    string sql = @"SELECT name, material_type_id, price, quantity_on_stock, 
                                          min_quantity, quantity_per_pack, unit 
                                   FROM Materials WHERE id = @id";
                    NpgsqlCommand cmd = new NpgsqlCommand(sql, conn);
                    cmd.Parameters.AddWithValue("@id", materialId.Value);
                    NpgsqlDataReader reader = cmd.ExecuteReader();

                    if (reader.Read())
                    {
                        txtName.Text = reader.GetString(0);
                        cmbMaterialType.SelectedValue = reader.GetInt32(1);
                        txtPrice.Text = reader.GetDecimal(2).ToString();
                        txtQuantityOnStock.Text = reader.GetDecimal(3).ToString();
                        txtMinQuantity.Text = reader.GetDecimal(4).ToString();
                        txtQuantityPerPack.Text = reader.GetInt32(5).ToString();
                        cmbUnit.Text = reader.GetString(6);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки данных: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadSelectedSuppliers()
        {
            try
            {
                using (NpgsqlConnection conn = new NpgsqlConnection(connectionString))
                {
                    conn.Open();
                    string sql = "SELECT supplier_id FROM MaterialSuppliers WHERE material_id = @materialId";
                    NpgsqlCommand cmd = new NpgsqlCommand(sql, conn);
                    cmd.Parameters.AddWithValue("@materialId", materialId.Value);
                    NpgsqlDataReader reader = cmd.ExecuteReader();

                    List<int> selectedIds = new List<int>();
                    while (reader.Read())
                    {
                        selectedIds.Add(reader.GetInt32(0));
                    }

                    // Выделяем выбранных поставщиков в ListBox
                    foreach (var item in lbSuppliers.Items)
                    {
                        DataRowView row = (DataRowView)item;
                        int supplierId = (int)row["id"];
                        if (selectedIds.Contains(supplierId))
                        {
                            lbSuppliers.SelectedItems.Add(item);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки поставщиков материала: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private bool ValidateInputs()
        {
            if (string.IsNullOrWhiteSpace(txtName.Text))
            {
                MessageBox.Show("Введите наименование материала", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }

            if (cmbMaterialType.SelectedValue == null)
            {
                MessageBox.Show("Выберите тип материала", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }

            if (!decimal.TryParse(txtPrice.Text, out decimal price) || price < 0)
            {
                MessageBox.Show("Цена должна быть положительным числом", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }

            if (!decimal.TryParse(txtMinQuantity.Text, out decimal minQty) || minQty < 0)
            {
                MessageBox.Show("Минимальное количество должно быть положительным числом", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }

            return true;
        }

        private void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            if (!ValidateInputs()) return;

            try
            {
                using (NpgsqlConnection conn = new NpgsqlConnection(connectionString))
                {
                    conn.Open();
                    NpgsqlTransaction transaction = conn.BeginTransaction();

                    string sql;
                    int currentMaterialId;

                    if (materialId.HasValue)
                    {
                        // Обновление материала
                        sql = @"UPDATE Materials 
                                SET name = @name, material_type_id = @typeId, price = @price,
                                    quantity_on_stock = @qty, min_quantity = @minQty,
                                    quantity_per_pack = @packQty, unit = @unit
                                WHERE id = @id";
                        NpgsqlCommand cmd = new NpgsqlCommand(sql, conn);
                        cmd.Parameters.AddWithValue("@name", txtName.Text);
                        cmd.Parameters.AddWithValue("@typeId", (int)cmbMaterialType.SelectedValue);
                        cmd.Parameters.AddWithValue("@price", decimal.Parse(txtPrice.Text));
                        cmd.Parameters.AddWithValue("@qty", decimal.Parse(txtQuantityOnStock.Text));
                        cmd.Parameters.AddWithValue("@minQty", decimal.Parse(txtMinQuantity.Text));
                        cmd.Parameters.AddWithValue("@packQty", int.Parse(txtQuantityPerPack.Text));
                        cmd.Parameters.AddWithValue("@unit", cmbUnit.Text);
                        cmd.Parameters.AddWithValue("@id", materialId.Value);
                        cmd.ExecuteNonQuery();
                        currentMaterialId = materialId.Value;

                        // Удаляем старые связи с поставщиками
                        sql = "DELETE FROM MaterialSuppliers WHERE material_id = @materialId";
                        cmd = new NpgsqlCommand(sql, conn);
                        cmd.Parameters.AddWithValue("@materialId", currentMaterialId);
                        cmd.ExecuteNonQuery();
                    }
                    else
                    {
                        // Добавление материала
                        sql = @"INSERT INTO Materials (name, material_type_id, price, quantity_on_stock, 
                                      min_quantity, quantity_per_pack, unit)
                                VALUES (@name, @typeId, @price, @qty, @minQty, @packQty, @unit)
                                RETURNING id";
                        NpgsqlCommand cmd = new NpgsqlCommand(sql, conn);
                        cmd.Parameters.AddWithValue("@name", txtName.Text);
                        cmd.Parameters.AddWithValue("@typeId", (int)cmbMaterialType.SelectedValue);
                        cmd.Parameters.AddWithValue("@price", decimal.Parse(txtPrice.Text));
                        cmd.Parameters.AddWithValue("@qty", decimal.Parse(txtQuantityOnStock.Text));
                        cmd.Parameters.AddWithValue("@minQty", decimal.Parse(txtMinQuantity.Text));
                        cmd.Parameters.AddWithValue("@packQty", int.Parse(txtQuantityPerPack.Text));
                        cmd.Parameters.AddWithValue("@unit", cmbUnit.Text);
                        currentMaterialId = (int)cmd.ExecuteScalar();
                    }

                    // Добавляем новые связи с поставщиками
                    foreach (var item in lbSuppliers.SelectedItems)
                    {
                        DataRowView row = (DataRowView)item;
                        int supplierId = (int)row["id"];

                        sql = "INSERT INTO MaterialSuppliers (material_id, supplier_id) VALUES (@materialId, @supplierId)";
                        NpgsqlCommand cmd = new NpgsqlCommand(sql, conn);
                        cmd.Parameters.AddWithValue("@materialId", currentMaterialId);
                        cmd.Parameters.AddWithValue("@supplierId", supplierId);
                        cmd.ExecuteNonQuery();
                    }

                    transaction.Commit();
                }

                DialogResult = true;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка сохранения: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}