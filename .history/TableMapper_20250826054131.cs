using System;
using System.Collections.Generic;
using Microsoft.Data.SqlClient;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Data;
using NPOI.SS.Formula.Functions;
using OpenQA.Selenium;



public class TableMapper : ITableMapper
{

    private const string _sourceConnectionString =
    "Data Source=DESKTOP-419JFLE;Initial Catalog=AAPCostoreTest;Integrated Security=True;TrustServerCertificate=True;";

    private const string _destinationConnectionString =
    "Data Source=DESKTOP-419JFLE;Initial Catalog=BostonDynamics;Integrated Security=True;TrustServerCertificate=True;";


    //Holds the data.
    private DataTable dataTable
    { get; set; }

    //Use the Table class' properties.

    private readonly Table _table;

    public TableMapper(Table table)
    {
        _table = table;
    }

    //For transferring primary keys in case.
    private string setIdentityInsertOn => $"SET IDENTITY_INSERT {_table.tableName} ON";
    private string setIdentityInsertOff => $"SET IDENTITY_INSERT {_table.tableName} OFF";


    //Selects all data from a table.
    //Modify for only certain data if needed.
    public DataTable Select()
    {
        try
        {
            using (SqlConnection sourceConnection = new SqlConnection(_sourceConnectionString))
            {
                sourceConnection.Open();

                string selectTableQuery = $"SELECT * FROM {_table.tableName}";
                SqlCommand selectCommand = new SqlCommand(selectTableQuery, sourceConnection);

                //Fill dataTable with data from the select query.
                SqlDataAdapter dataAdapter = new SqlDataAdapter(selectCommand);
                dataTable = new DataTable();
                dataAdapter.Fill(dataTable);

                return dataTable;
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine(ex.Message);
            return dataTable;
        }
    }


    public void Insert()
    {
        try
        {
            using (SqlConnection destinationConnection = new SqlConnection(_destinationConnectionString))
            {
                destinationConnection.Open();
                using (SqlTransaction transaction = destinationConnection.BeginTransaction())
            {
                if (_table.primaryKeyInsert)
                {
                    SqlCommand setOnCmd = new SqlCommand(setIdentityInsertOn, destinationConnection);
                    setOnCmd.ExecuteNonQuery();
                }

                //Loop through each row from data row.
                foreach (DataRow row in dataTable.Rows)
                {
                    //Update query using the provided column names and the same table name from the select query.
                    string insertQuery = $"\n\nINSERT INTO {_table.tableName} ([";
                    string valuesQuery = "\n\nVALUES (";
                    for (int i = _table.primaryKeyInsert ? 0 : 1; i < dataTable.Columns.Count; i++)
                    {

                        insertQuery += dataTable.Columns[i].ColumnName;
                        valuesQuery += $"@{dataTable.Columns[i].ColumnName}";

                        if (i < (dataTable.Columns.Count - 1))
                        {
                            insertQuery += "],[";
                            valuesQuery += ",";
                        }
                    }
                    insertQuery += "])" + valuesQuery + ")";

                    Console.WriteLine(insertQuery);

                    SqlCommand command = new SqlCommand(insertQuery, destinationConnection);

                    //Use column names as parameters automatically.
                    for (int i = _table.primaryKeyInsert ? 0 : 1; i < dataTable.Columns.Count; i++)
                    {
                        command.Parameters.AddWithValue($"@{dataTable.Columns[i].ColumnName}", row[dataTable.Columns[i].ColumnName]);
                    }

                    command.ExecuteNonQuery();
                }

                //Setting auto incrementing off if it was turned on.
                if (_table.primaryKeyInsert)
                {
                    SqlCommand setOffCmd = new SqlCommand(setIdentityInsertOff, destinationConnection);
                    setOffCmd.ExecuteNonQuery();
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine("Insert Did not work");
            Console.WriteLine(ex.ToString());
        }

        Console.WriteLine("Data transfer complete.");
    }
}

