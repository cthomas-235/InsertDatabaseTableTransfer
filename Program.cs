class Program
{
    static void Main()
    {
        var table = new Table
        {
            //Table name
            tableName = "Table",

            //Enable/disable primary key column insert. To make sure there are no duplicate keys.
            primaryKeyInsert = false
        };

        //Use Table class's public properties.
        var tableMapper = new TableMapper(table);

        tableMapper.Select();

        tableMapper.Insert();
    }
}