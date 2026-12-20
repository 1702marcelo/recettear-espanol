using System;
using System.IO;
using System.Text;
using System.Threading;

namespace RecettearES
{
    internal static class Programa
    {
        internal const string Version="1.1.0";
        static void Ayuda()
        {
            Console.WriteLine("Instalar.cmd [carpeta] [--si]");
            Console.WriteLine("Verificar.cmd [carpeta]");
            Console.WriteLine("Jugar.cmd [carpeta]");
            Console.WriteLine("Steam.cmd [carpeta]");
            Console.WriteLine("Lectura.cmd [carpeta]");
            Console.WriteLine("Restaurar.cmd [carpeta] [--si]");
            Console.WriteLine("Si no indicas una carpeta se buscará el juego en Steam. Escribe entre comillas las rutas con espacios.");
            Console.WriteLine("El parámetro --si confirma la operación sin preguntar.");
        }
        [MTAThread]
        static int Main(string[] args)
        {
            try
            {
                Console.OutputEncoding=new UTF8Encoding(false);
                Console.WriteLine("Recettear en español · Traducción no oficial · "+Version);
                string raiz=Directory.GetParent(AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\','/')).FullName;
                if(args.Length==0){Ayuda();return 0;}
                string tarea=args[0].ToLowerInvariant(),ruta=null;
                bool automatico=false;
                for(int i=1;i<args.Length;++i)
                {
                    if(args[i]=="--ayuda" || args[i]=="/?" || args[i]=="--help"){Ayuda();return 0;}
                    if(args[i]=="--si")automatico=true;
                    else if(ruta==null && !args[i].StartsWith("--",StringComparison.Ordinal))ruta=args[i];
                    else {Ayuda();return 2;}
                }
                string juego=Steam.Ubicar(ruta,automatico);
                if(juego==null){Console.WriteLine("Operación cancelada.");return 0;}
                Console.WriteLine("Carpeta del juego");
                Console.WriteLine(juego);
                bool nuevo;
                using(var unico=new Mutex(true,InicioSteam.Unico,out nuevo))
                {
                    if(!nuevo)throw new InvalidOperationException("Ya se está ejecutando otra operación de este parche.");
                    var instalacion=new Instalacion(juego,raiz);
                    switch(tarea)
                    {
                        case "instalar":
                            if(instalacion.Instalar(automatico))InicioSteam.Instrucciones();
                            break;
                        case "steam":
                            instalacion.ComprobarSesion();
                            InicioSteam.Instrucciones();
                            break;
                        case "verificar": instalacion.Verificar();break;
                        case "jugar": instalacion.Jugar();break;
                        case "lectura": instalacion.CrearLectura();break;
                        case "restaurar": instalacion.Restaurar(automatico);break;
                        default: Ayuda();return 2;
                    }
                }
                return 0;
            }
            catch(Exception e)
            {
                Console.Error.WriteLine("No se pudo completar la operación.");
                for(var actual=e;actual!=null;actual=actual.InnerException)
                {
                    Console.Error.WriteLine(actual.Message);
                    if(actual is DllNotFoundException || actual is System.Runtime.InteropServices.COMException)
                        Console.Error.WriteLine("Para la introducción hace falta Media Foundation. En Windows N comprueba el paquete de características multimedia.");
                }
                return 1;
            }
        }
    }
}
