using System.Runtime.InteropServices;

namespace CooperativaAlfa.Api.Data;

/// <summary>
/// Wrapper fino sobre a biblioteca nativa do SQLite (libsqlite3), acessada
/// via P/Invoke.
///
/// POR QUE P/INVOKE EM VEZ DE MICROSOFT.DATA.SQLITE (EF Core)?
/// O driver oficial (Microsoft.Data.Sqlite / EF Core) é distribuído via
/// NuGet. O ambiente onde este projeto foi montado tinha acesso de rede
/// restrito e não conseguia baixar pacotes do NuGet — porém a biblioteca
/// nativa do SQLite (libsqlite3) já vem no sistema operacional (pacote
/// `libsqlite3-0` do apt), então acessá-la diretamente via P/Invoke
/// permite ter um banco de dados relacional real e funcional sem
/// depender de nenhum pacote externo do .NET.
///
/// Se você tiver acesso normal ao NuGet, o caminho recomendado para
/// produção é trocar esta classe por Microsoft.Data.Sqlite/EF Core — a
/// interface IClienteRepository já isola essa troca (veja
/// SqliteClienteRepository).
/// </summary>
internal static class SqliteNative
{
    private const string LibSqlite = "libsqlite3.so.0";

    public const int SQLITE_OK = 0;
    public const int SQLITE_ROW = 100;
    public const int SQLITE_DONE = 101;

    // SQLITE_TRANSIENT: instrui o SQLite a copiar a string internamente,
    // porque o buffer gerenciado do .NET pode ser movido/coletado depois.
    private static readonly IntPtr SQLITE_TRANSIENT = new(-1);

    [DllImport(LibSqlite, CallingConvention = CallingConvention.Cdecl)]
    private static extern int sqlite3_open(byte[] filename, out IntPtr db);

    [DllImport(LibSqlite, CallingConvention = CallingConvention.Cdecl)]
    private static extern int sqlite3_close(IntPtr db);

    [DllImport(LibSqlite, CallingConvention = CallingConvention.Cdecl)]
    private static extern int sqlite3_prepare_v2(IntPtr db, byte[] sql, int nBytes, out IntPtr stmt, IntPtr tail);

    [DllImport(LibSqlite, CallingConvention = CallingConvention.Cdecl)]
    private static extern int sqlite3_step(IntPtr stmt);

    [DllImport(LibSqlite, CallingConvention = CallingConvention.Cdecl)]
    private static extern int sqlite3_finalize(IntPtr stmt);

    [DllImport(LibSqlite, CallingConvention = CallingConvention.Cdecl)]
    private static extern int sqlite3_bind_int(IntPtr stmt, int index, int val);

    [DllImport(LibSqlite, CallingConvention = CallingConvention.Cdecl)]
    private static extern int sqlite3_bind_text(IntPtr stmt, int index, byte[] value, int n, IntPtr destructor);

    [DllImport(LibSqlite, CallingConvention = CallingConvention.Cdecl)]
    private static extern int sqlite3_column_int(IntPtr stmt, int col);

    [DllImport(LibSqlite, CallingConvention = CallingConvention.Cdecl)]
    private static extern IntPtr sqlite3_column_text(IntPtr stmt, int col);

    [DllImport(LibSqlite, CallingConvention = CallingConvention.Cdecl)]
    private static extern IntPtr sqlite3_errmsg(IntPtr db);

    public sealed class SqliteException : Exception
    {
        public SqliteException(string message) : base(message) { }
    }

    public sealed class Connection : IDisposable
    {
        public IntPtr Handle { get; }

        public Connection(string caminhoArquivo)
        {
            byte[] path = ParaUtf8ComZeroFinal(caminhoArquivo);
            int rc = sqlite3_open(path, out IntPtr db);
            Handle = db;
            if (rc != SQLITE_OK)
                throw new SqliteException($"Falha ao abrir banco SQLite '{caminhoArquivo}' (código {rc}).");
        }

        public void Executar(string sql, params object[] parametros)
        {
            using var stmt = Preparar(sql, parametros);
            int rc = sqlite3_step(stmt.Handle);
            if (rc != SQLITE_DONE && rc != SQLITE_ROW)
                throw new SqliteException($"Falha ao executar SQL '{sql}': {UltimoErro()}");
        }

        public Statement Preparar(string sql, params object[] parametros)
        {
            byte[] sqlBytes = ParaUtf8ComZeroFinal(sql);
            int rc = sqlite3_prepare_v2(Handle, sqlBytes, sqlBytes.Length, out IntPtr stmtHandle, IntPtr.Zero);
            if (rc != SQLITE_OK)
                throw new SqliteException($"Falha ao preparar SQL '{sql}': {UltimoErro()}");

            var stmt = new Statement(stmtHandle);
            for (int i = 0; i < parametros.Length; i++)
            {
                int posicao = i + 1; // parâmetros do SQLite são 1-indexed
                switch (parametros[i])
                {
                    case int valorInt:
                        sqlite3_bind_int(stmt.Handle, posicao, valorInt);
                        break;
                    case string valorTexto:
                        byte[] textoBytes = ParaUtf8SemZeroFinal(valorTexto);
                        sqlite3_bind_text(stmt.Handle, posicao, textoBytes, textoBytes.Length, SQLITE_TRANSIENT);
                        break;
                    default:
                        throw new NotSupportedException($"Tipo de parâmetro não suportado: {parametros[i]?.GetType()}");
                }
            }
            return stmt;
        }

        public string UltimoErro()
        {
            IntPtr ptr = sqlite3_errmsg(Handle);
            return ptr == IntPtr.Zero ? "erro desconhecido" : Marshal.PtrToStringUTF8(ptr) ?? "erro desconhecido";
        }

        public void Dispose() => sqlite3_close(Handle);

        private static byte[] ParaUtf8ComZeroFinal(string texto)
        {
            byte[] semZero = System.Text.Encoding.UTF8.GetBytes(texto);
            byte[] comZero = new byte[semZero.Length + 1];
            Array.Copy(semZero, comZero, semZero.Length);
            return comZero;
        }

        private static byte[] ParaUtf8SemZeroFinal(string texto) => System.Text.Encoding.UTF8.GetBytes(texto);
    }

    public sealed class Statement : IDisposable
    {
        public IntPtr Handle { get; }
        public Statement(IntPtr handle) => Handle = handle;

        /// <summary>Avança para a próxima linha. Retorna false quando não há mais linhas.</summary>
        public bool Proximo()
        {
            int rc = sqlite3_step(Handle);
            if (rc == SQLITE_ROW) return true;
            if (rc == SQLITE_DONE) return false;
            throw new SqliteException($"Falha ao iterar resultado (código {rc}).");
        }

        public int ColunaInt(int indice) => sqlite3_column_int(Handle, indice);

        public string ColunaTexto(int indice)
        {
            IntPtr ptr = sqlite3_column_text(Handle, indice);
            return ptr == IntPtr.Zero ? string.Empty : Marshal.PtrToStringUTF8(ptr) ?? string.Empty;
        }

        public void Dispose() => sqlite3_finalize(Handle);
    }
}
