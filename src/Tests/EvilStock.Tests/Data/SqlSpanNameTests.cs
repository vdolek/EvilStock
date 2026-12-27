using EvilBrains.EvilStock.Data;
using Npgsql;

namespace EvilBrains.EvilStock.Tests.Data;

public class SqlSpanNameTests
{
    [Test]
    public void ACommandIsNamedByItsOperationAndFirstTable()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(SqlSpanName.Of("SELECT t.\"Id\" FROM \"Transactions\" AS t INNER JOIN \"Portfolios\" AS p ON t.\"PortfolioId\" = p.\"Id\""), Is.EqualTo("SELECT Transactions"));
            Assert.That(SqlSpanName.Of("-- a tag\nSELECT count(*)::int FROM (SELECT 1 FROM \"Prices\" AS p) AS s"), Is.EqualTo("SELECT Prices"));
            Assert.That(SqlSpanName.Of("INSERT INTO \"Prices\" (\"AssetId\", \"Day\") VALUES (@p0, @p1)"), Is.EqualTo("INSERT Prices"));
            Assert.That(SqlSpanName.Of("UPDATE \"WalletAddresses\" AS w SET \"Cursor\" = @p WHERE w.\"Id\" = @id"), Is.EqualTo("UPDATE WalletAddresses"));
            Assert.That(SqlSpanName.Of("DELETE FROM \"Entries\" AS e WHERE e.\"Id\" = @id"), Is.EqualTo("DELETE Entries"));
            Assert.That(SqlSpanName.Of("SELECT pg_try_advisory_lock(@key)"), Is.EqualTo("SELECT"));
            Assert.That(SqlSpanName.Of("SELECT 1 WHERE @a = 'moved into \"Jane Doe\" account'"), Is.EqualTo("SELECT"), "a span name never holds a literal");
            Assert.That(SqlSpanName.Of("SELECT 1 FROM \"public\".\"Prices\" AS p"), Is.EqualTo("SELECT public.Prices"));
            Assert.That(SqlSpanName.Of(" "), Is.EqualTo("postgresql"));
        }
    }

    [TestCase("SELECT 'it''s from \"Secret\"'")]
    [TestCase("SELECT E'it\\'s from \"Secret\"'")]
    [TestCase("SELECT $$from \"Secret\"$$")]
    [TestCase("SELECT $tag$from $$ \"Secret\" from \"Secret\"$tag$")]
    [TestCase("SELECT 1 -- from \"Secret\"")]
    [TestCase("SELECT 1 /* /* nested */ from \"Secret\" */")]
    [TestCase("SELECT 'without an end from \"Secret\"")]
    public void ALiteralAndACommentStayOutOfTheName(string sql)
    {
        Assert.That(SqlSpanName.Of(sql), Is.EqualTo("SELECT"));
    }

    [Test]
    public void AQuotedNameThatLooksLikeALiteralOrACommentHidesNothing()
    {
        Assert.That(SqlSpanName.Of("SELECT 1 AS \"it's -- /*\" FROM \"Prices\""), Is.EqualTo("SELECT Prices"));
    }

    [Test]
    public void ABatchIsNamedByItsDistinctCommands()
    {
        using var batch = new NpgsqlBatch
        {
            BatchCommands =
            {
                new NpgsqlBatchCommand("INSERT INTO \"Transactions\" VALUES (@a)"),
                new NpgsqlBatchCommand("INSERT INTO \"Entries\" VALUES (@b)"),
                new NpgsqlBatchCommand("INSERT INTO \"Entries\" VALUES (@c)"),
            },
        };

        Assert.That(SqlSpanName.Of(batch), Is.EqualTo("INSERT Transactions, INSERT Entries"));
    }
}
