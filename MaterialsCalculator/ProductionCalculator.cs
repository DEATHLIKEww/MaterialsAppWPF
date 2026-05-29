using System;
using Npgsql;

namespace MaterialsAppWPF
{
    public static class ProductionCalculator
    {
        static string connectionString = "Host=localhost;Database=materials;Username=postgres;Password=admin";

        public static int CalculateProductQuantity(int productTypeId, int materialTypeId, int rawMaterialAmount, double param1, double param2)
        {
            try
            {
                using (NpgsqlConnection conn = new NpgsqlConnection(connectionString))
                {
                    conn.Open();

                    // Получаем коэффициент типа продукции
                    string productSql = "SELECT coefficient FROM ProductTypes WHERE id = @id";
                    NpgsqlCommand productCmd = new NpgsqlCommand(productSql, conn);
                    productCmd.Parameters.AddWithValue("@id", productTypeId);
                    object productCoeff = productCmd.ExecuteScalar();

                    if (productCoeff == null) return -1;

                    // Получаем процент потерь материала
                    string materialSql = "SELECT loss_percent FROM MaterialTypes WHERE id = @id";
                    NpgsqlCommand materialCmd = new NpgsqlCommand(materialSql, conn);
                    materialCmd.Parameters.AddWithValue("@id", materialTypeId);
                    object lossPercent = materialCmd.ExecuteScalar();

                    if (lossPercent == null) return -1;

                    // Расчёт
                    double coeff = Convert.ToDouble(productCoeff);
                    double loss = Convert.ToDouble(lossPercent) / 100;
                    double needPerUnit = param1 * param2 * coeff;

                    // С учётом потерь
                    double needWithLoss = needPerUnit * (1 + loss);

                    // Количество продукции
                    int result = (int)(rawMaterialAmount / needWithLoss);

                    return result;
                }
            }
            catch
            {
                return -1;
            }
        }
    }
}