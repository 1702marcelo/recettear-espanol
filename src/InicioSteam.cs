using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace RecettearES
{
    // Entrada opcional para los parámetros de lanzamiento de la aplicación 70400.
    // Steam sustituye %command% por el programa que eligió el jugador.
    // Solo se inicia el juego conocido o su configurador, nunca un comando libre.
    internal static class InicioSteam
    {
        internal const string Unico=@"Local\RecettearES_Instalacion_70400";
        internal static string Parametro()
        {
            string aplicacion=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"RecettearSteam.exe");
            return "\""+aplicacion+"\" %command%";
        }
        internal static void Instrucciones()
        {
            Console.WriteLine();
            Console.WriteLine("Para jugar desde la biblioteca o el acceso de Steam");
            Console.WriteLine("En Steam, abre las Propiedades de Recettear y entra en General.");
            Console.WriteLine("Busca Configuraciones de lanzamiento o Parámetros de lanzamiento.");
            Console.WriteLine("Pega la línea completa, incluidas las comillas y %command%.");
            Console.WriteLine("Si ya tienes otro parámetro, consérvalo y usa Jugar.cmd.");
            Console.WriteLine();
            Console.WriteLine(Parametro());
            Console.WriteLine();
            Console.WriteLine("Conserva la carpeta del parche. Quita esta línea antes de moverla o desinstalar.");
        }

        // Cuando Jugar.cmd acaba de pedir a Steam que inicie el mismo juego,
        // es Jugar.cmd quien verifica y traduce la sesión. El identificador
        // existe únicamente mientras esa ejecución espera la ventana.
        internal static string Peticion(string archivo)
        {
            string ruta=Path.GetFullPath(archivo).ToUpperInvariant();
            return @"Local\RecettearES_Jugar_70400_"+Huellas.Datos(Encoding.UTF8.GetBytes(ruta));
        }
        static bool DesdeJugar(string archivo)
        {
            EventWaitHandle aviso;
            if(!EventWaitHandle.TryOpenExisting(Peticion(archivo),out aviso))return false;
            using(aviso)return aviso.WaitOne(0);
        }
        static string Ruta(string[] args)
        {
            if(args.Length<1)throw new ArgumentException("Este programa se abre desde Steam. Para jugar a mano, usa Jugar.cmd.");
            string ruta=Path.GetFullPath(string.Join(" ",args));
            foreach(string dir in Steam.Buscar())
            foreach(string nombre in new[]{"recettear.exe","custom.exe"})
            {
                string correcto=Path.GetFullPath(Path.Combine(dir,nombre));
                if(!string.Equals(ruta,correcto,StringComparison.OrdinalIgnoreCase))continue;
                string suma=Huellas.Archivo(correcto);
                if(suma!=Huellas.Original[nombre] && !(nombre=="custom.exe" && suma==Interfaz.ConfigES))
                    throw new InvalidDataException("Steam inició una edición diferente. Revisa la versión de Recettear antes de jugar.");
                return correcto;
            }
            throw new InvalidDataException("No se reconoció la ruta del juego de Steam. Usa solamente la línea que muestra Steam.cmd.");
        }
        internal static void AbrirOriginal(string archivo)
        {
            var orden=new ProcessStartInfo(archivo);
            orden.UseShellExecute=false;
            orden.WorkingDirectory=Path.GetDirectoryName(archivo);
            using(var original=Process.Start(orden))
                if(original==null)throw new IOException("No se pudo iniciar Recettear.");
        }
        static void Estado(string texto)
        {
            // Diagnóstico local de la última sesión, sin usuario, rutas ni partidas.
            try
            {
                string salida=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"UltimoInicio.txt");
                if(File.Exists(salida) && (File.GetAttributes(salida)&FileAttributes.ReparsePoint)!=0)return;
                File.WriteAllText(salida,"Recettear en español "+Programa.Version+Environment.NewLine+texto,new UTF8Encoding(false));
            }
            catch(IOException) { }
            catch(UnauthorizedAccessException) { }
        }
        internal static void Ejecutar(string[] args)
        {
            string archivo=Ruta(args);
            string juego=Path.GetDirectoryName(archivo);
            string raiz=Directory.GetParent(AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\','/')).FullName;
            bool configurador=Path.GetFileName(archivo)=="custom.exe";
            bool nuevo;
            using(var unico=new Mutex(true,Unico,out nuevo))
            {
                if(!nuevo)
                {
                    if(!configurador && DesdeJugar(archivo))
                    {
                        AbrirOriginal(archivo);
                        Estado("Inicio solicitado por Jugar.cmd. Ese comando comprueba las etiquetas.");
                        return;
                    }
                    throw new InvalidOperationException("Hay una operación del parche en curso. Vuelve a abrir el juego cuando termine.");
                }
                if(configurador || !Directory.Exists(Path.Combine(juego,Instalacion.Copia)))
                {
                    AbrirOriginal(archivo);
                    Estado(configurador?"Configurador de Recettear.":"Juego original. No hay una traducción instalada.");
                    return;
                }
                using(var salida=new StringWriter())
                {
                    Console.SetOut(salida);
                    new Instalacion(juego,raiz).Jugar(true);
                    Estado(salida.ToString());
                }
            }
        }

        [STAThread]
        static int Main(string[] args)
        {
            try
            {
                Ejecutar(args);
                return 0;
            }
            catch(Exception e)
            {
                Estado("No se completó el inicio. Comprueba la instalación con Verificar.cmd.");
                MessageBox.Show(e.Message+"\r\n\r\nSi necesitas volver al inicio normal, retira la línea del parche en las propiedades de Recettear en Steam.",
                    "Recettear en español",MessageBoxButtons.OK,MessageBoxIcon.Warning);
                return 1;
            }
        }
    }
}
