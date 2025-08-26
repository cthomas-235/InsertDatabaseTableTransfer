using System;
using System.Collections.Generic;
using Microsoft.Data.SqlClient;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Data;



public class TableMapper : ITableMapper
{
    private const string _sourceConnectionString =
    "";

    private const string _destinationConnectionString =
    "";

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

        using (SqlConnection destinationConnection = new SqlConnection(_destinationConnectionString))
        {
            destinationConnection.Open();

            //transaction assigned to be used as a parameter.
            SqlTransaction transaction;
            transaction = destinationConnection.BeginTransaction();

            try
            {
                if (_table.primaryKeyInsert)
                {
                    SqlCommand setOnCmd = new SqlCommand(setIdentityInsertOn, destinationConnection, transaction);
                    setOnCmd.ExecuteNonQuery();
                }

                //Loop through each row from dataTable.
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

                    SqlCommand command = new SqlCommand(insertQuery, destinationConnection, transaction);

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
                    SqlCommand setOffCmd = new SqlCommand(setIdentityInsertOff, destinationConnection, transaction);
                    setOffCmd.ExecuteNonQuery();
                }

                transaction.Commit();
                Console.WriteLine("Data transfer is done.");
            }
            catch (Exception ex)
            {
                Console.WriteLine("Commit Exception Type: {0}", ex.GetType());
                Console.WriteLine("  Message: {0}", ex.Message);

                // Attempt to roll back the transaction.
                try
                {

                    transaction.Rollback();

                }
                catch (Exception ex2)
                {
                    // This catch block will handle any errors that may have occurred
                    // on the server that would cause the rollback to fail, such as
                    // a closed connection.
                    Console.WriteLine("Rollback Exception Type: {0}", ex2.GetType());
                    Console.WriteLine("  Message: {0}", ex2.Message);
                }
            }
        }
    }
    
}

