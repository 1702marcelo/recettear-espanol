using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace RecettearES
{
    // Localización de los textos que el juego mantiene en sus tablas de datos.
    // Se usa con Steam o Jugar.cmd. El archivo recettear.exe queda siempre intacto.
    internal static class Etiquetas
    {
        const string SumaTextos="0a6b46021844c36c726dd0f69ebd9905265bfc87a4165091ec5f6022381dae1e";
        const string SumaTabla="5d28a8f1e60fd70e3d4a14caba12c1716d5c63eb30b0d116716a0d1f59725259";
        const string Titulo="RECETTEAR Ver. 1.108";
        const string Archivo="recettear.exe";
        // Intervalo de datos estáticos de esta edición. Nunca se accede al código.
        const int Desde=0x126800, Hasta=0x202600;
        const int Base=0x400000, Ajuste=0x1800;
        const uint Lectura=0x10, Escritura=0x20, Operacion=0x8;

        sealed class Etiqueta
        {
            internal int inicio;
            internal byte[] en,es;
            internal bool referencia;
            internal IntPtr Direccion {get{return new IntPtr(Base+Ajuste+inicio);}}
        }
        static int Hex(string n){return int.Parse(n,NumberStyles.AllowHexSpecifier,CultureInfo.InvariantCulture);}
        static void Exigir(bool ok)
        {
            if(!ok)throw new InvalidDataException("Las etiquetas de los menús no corresponden a esta edición.");
        }
        static List<Etiqueta> Preparar(string juego,string raiz)
        {
            byte[] original=File.ReadAllBytes(Path.Combine(juego,Archivo));
            Huellas.Comprobar(original,Huellas.Original[Archivo],Archivo);
            string ruta=Path.Combine(raiz,"texto","interfaz","juego.txt");
            byte[] datos=File.ReadAllBytes(ruta);
            Huellas.Comprobar(datos,SumaTextos,"texto/interfaz/juego.txt");
            var win=Encoding.GetEncoding(1252,EncoderFallback.ExceptionFallback,DecoderFallback.ExceptionFallback);
            var textos=new List<Etiqueta>();
            var nombres=new HashSet<int>();
            var referencias=new List<Etiqueta>();
            var tabla=new byte[Hasta-Desde];
            Buffer.BlockCopy(original,Desde,tabla,0,tabla.Length);
            int ultimo=Desde;
            foreach(string fila in new UTF8Encoding(false,true).GetString(datos).Split('\n'))
            {
                if(fila.Length==0 || fila[0]=='#')continue;
                int tab=fila.IndexOf('\t');
                string[] p=(tab<0?fila:fila.Substring(0,tab)).Split(' ');
                Exigir(p.Length==3);
                int inicio=Hex(p[1]);
                bool esNombre=p[0]=="P";
                int largo=esNombre?4:int.Parse(p[2],CultureInfo.InvariantCulture);
                Exigir(inicio>=ultimo && largo>0 && largo<=256 && inicio<=Hasta-largo);
                ultimo=inicio+largo;
                var e=new Etiqueta{inicio=inicio,referencia=esNombre,en=new byte[largo],es=new byte[largo]};
                Buffer.BlockCopy(original,inicio,e.en,0,largo);
                if(esNombre)
                {
                    // Once nombres largos comparten el espacio de otras etiquetas.
                    // Solo se admiten referencias de nombre a nombre dentro de la tabla.
                    int anterior=BitConverter.ToInt32(e.en,0)-Base-Ajuste;
                    Exigir(inicio%4==0 && anterior>=Desde && anterior<Hasta && tab<0);
                    e.es=BitConverter.GetBytes(checked(Hex(p[2])+Base+Ajuste));
                    referencias.Add(e);
                }
                else
                {
                    Exigir(tab>0 && (p[0]=="W" || p[0]=="J"));
                    string valor=fila.Substring(tab+1).Replace(@"\s"," ").Replace(@"\n","\n");
                    byte[] t=p[0]=="W"?win.GetBytes(valor):
                        inicio==0x1D06BC?Fuente.Velocidad(valor):Fuente.Codificar(valor);
                    Exigir(t.Length>0 && t.Length<largo);
                    Buffer.BlockCopy(t,0,e.es,0,t.Length);
                    textos.Add(e);
                    nombres.Add(inicio);
                }
                Buffer.BlockCopy(e.es,0,tabla,inicio-Desde,largo);
            }
            Exigir(textos.Count==813 && referencias.Count==11);
            foreach(var e in referencias)Exigir(nombres.Contains(BitConverter.ToInt32(e.es,0)-Base-Ajuste));
            Huellas.Comprobar(tabla,SumaTabla,"tabla de menús en español");
            textos.AddRange(referencias);
            return textos;
        }
        internal static void Validar(string juego,string raiz){Preparar(juego,raiz);}

        [DllImport("kernel32.dll", SetLastError=true)]
        static extern IntPtr OpenProcess(uint permiso,bool heredar,int pid);
        [DllImport("kernel32.dll", SetLastError=true)]
        static extern bool ReadProcessMemory(IntPtr proceso, IntPtr lugar, [Out] byte[] texto,UIntPtr longitud,out UIntPtr leidos);
        [DllImport("kernel32.dll", SetLastError=true)]
        static extern bool WriteProcessMemory(IntPtr proceso,IntPtr lugar,byte[] texto,UIntPtr longitud,out UIntPtr escritos);
        [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr handle);

        static byte[] Leer(IntPtr juego,Etiqueta e)
        {
            byte[] b=new byte[e.en.Length];
            UIntPtr n;
            if(!ReadProcessMemory(juego,e.Direccion,b,(UIntPtr)b.Length,out n) || n.ToUInt64()!=(ulong)b.Length)
                throw new Win32Exception(Marshal.GetLastWin32Error());
            return b;
        }
        static bool Igual(byte[] a,byte[] b)
        {
            if(a.Length!=b.Length)return false;
            for(int i=0;i<a.Length;i++)if(a[i]!=b[i])return false;
            return true;
        }
        static void Cambiar(IntPtr juego,Etiqueta e,bool espanol)
        {
            byte[] texto=espanol?e.es:e.en;
            if(!Igual(Leer(juego,e),espanol?e.en:e.es))
                throw new IOException("Se modificó una etiqueta. Cierra el juego y vuelve a iniciar con Jugar.cmd.");
            UIntPtr n;
            if(!WriteProcessMemory(juego,e.Direccion,texto,(UIntPtr)texto.Length,out n) ||
               n.ToUInt64()!=(ulong)texto.Length)throw new Win32Exception(Marshal.GetLastWin32Error());
        }
        static Process Local(string archivo)
        {
            foreach(var p in Process.GetProcessesByName("recettear"))
            {
                try
                {
                    if(!p.HasExited && string.Equals(p.MainModule.FileName,archivo,StringComparison.OrdinalIgnoreCase))return p;
                }
                catch(InvalidOperationException) { }
                catch(Win32Exception) { }
                p.Dispose();
            }
            return null;
        }
        static Process Abrir(string archivo,bool desdeSteam)
        {
            if(desdeSteam)return Esperar(archivo,true);
            using(var peticion=new EventWaitHandle(true,EventResetMode.ManualReset,InicioSteam.Peticion(archivo)))
                return Esperar(archivo,false);
        }
        static Process Esperar(string archivo,bool desdeSteam)
        {
            Process p=Local(archivo);
            if(p==null)
            {
                if(desdeSteam)
                {
                    Console.WriteLine("Inicio desde la biblioteca de Steam.");
                    InicioSteam.AbrirOriginal(archivo);
                }
                else
                {
                    Console.WriteLine("Abriendo Recettear desde Steam…");
                    Process.Start(new ProcessStartInfo("steam://rungameid/70400"){UseShellExecute=true});
                }
            }
            var reloj=Stopwatch.StartNew();
            while(reloj.Elapsed.TotalSeconds<120)
            {
                if(p==null)p=Local(archivo);
                if(p!=null)
                {
                    p.Refresh();
                    if(p.HasExited)throw new IOException("El juego se cerró durante el inicio.");
                    if(p.MainWindowTitle.StartsWith(Titulo,StringComparison.Ordinal) && p.MainWindowHandle!=IntPtr.Zero)
                    {
                        // Dar tiempo al motor para completar la creación de la ventana.
                        Thread.Sleep(1200);
                        p.Refresh();
                        if(!p.HasExited && p.MainWindowTitle.StartsWith(Titulo,StringComparison.Ordinal))return p;
                    }
                }
                Thread.Sleep(250);
            }
            if(p!=null)p.Dispose();
            throw new IOException("No se encontró la ventana de Recettear 1.108. Inicia el juego en Steam y abre Jugar.cmd en la pantalla de título.");
        }
        static void Traducir(Process p,string archivo,List<Etiqueta> etiquetas)
        {
            // Se comprueba el proceso de Recettear, su ubicación, su versión y
            // todos los textos antes de aplicar el primer cambio. Sin elevación.
            Exigir(!p.HasExited && p.MainModule.BaseAddress.ToInt64()==Base &&
                string.Equals(p.MainModule.FileName,archivo,StringComparison.OrdinalIgnoreCase) &&
                p.MainWindowTitle.StartsWith(Titulo,StringComparison.Ordinal));
            Exigir(Huellas.Archivo(archivo)==Huellas.Original[Archivo]);
            IntPtr juego=OpenProcess(Lectura|Escritura|Operacion,false,p.Id);
            if(juego==IntPtr.Zero)throw new Win32Exception(Marshal.GetLastWin32Error());
            try
            {
                Exigir(!p.HasExited);
                var pendientes=new List<Etiqueta>();
                foreach(var e in etiquetas)
                {
                    byte[] actual=Leer(juego,e);
                    if(Igual(actual,e.es))continue;
                    if(!Igual(actual,e.en))
                        throw new InvalidDataException("Texto inesperado en la etiqueta "+e.inicio.ToString("X")+". No se aplicaron cambios a esta sesión.");
                    pendientes.Add(e);
                }
                var cambiadas=new List<Etiqueta>();
                try
                {
                    foreach(var e in pendientes)
                    {
                        Cambiar(juego,e,true);
                        cambiadas.Add(e);
                    }
                    foreach(var e in etiquetas)Exigir(Igual(Leer(juego,e),e.es));
                }
                catch
                {
                    cambiadas.Reverse();
                    foreach(var e in cambiadas)
                    {
                        try {Cambiar(juego,e,false);}
                        catch(Exception) {Console.WriteLine("Cierra el juego para descartar los cambios de esta sesión.");break;}
                    }
                    throw;
                }
                Console.WriteLine("Verificadas 813 etiquetas de la sesión y 11 referencias a nombres en español.");
            }
            finally {CloseHandle(juego);}
        }
        internal static void Jugar(string juego,string raiz,bool desdeSteam)
        {
            string ruta=Path.GetFullPath(Path.Combine(juego,Archivo));
            var etiquetas=Preparar(juego,raiz);
            using(var proceso=Abrir(ruta,desdeSteam))
            {
                Traducir(proceso,ruta,etiquetas);
                Barra.Traducir(proceso.MainWindowHandle);
            }
            Console.WriteLine("¡Listo! Los menús de esta sesión están en español.");
        }
    }
}
