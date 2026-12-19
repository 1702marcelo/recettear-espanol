using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace RecettearES
{
    internal static class Steam
    {
        static readonly StringComparer Mismo=StringComparer.OrdinalIgnoreCase;
        internal static IEnumerable<string> Buscar()
        {
            var bibliotecas=new HashSet<string>(Mismo);
            var candidatas=new HashSet<string>(Mismo);
            using(var usuario=Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam"))
                if(usuario!=null)bibliotecas.Add(usuario.GetValue("SteamPath") as string);
            using(var maquina=Registry.LocalMachine.OpenSubKey(@"SOFTWARE\WOW6432Node\Valve\Steam"))
                if(maquina!=null)bibliotecas.Add(maquina.GetValue("InstallPath") as string);

            bibliotecas.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),"Steam"));
            foreach(string steam in new List<string>(bibliotecas))
            {
                if(string.IsNullOrWhiteSpace(steam))continue;
                foreach(string carpeta in new[]{"steamapps","config"})
                {
                    string archivo=Path.Combine(steam,carpeta,"libraryfolders.vdf");
                    if(!File.Exists(archivo))continue;
                    try
                    {
                        foreach(string linea in File.ReadLines(archivo,Encoding.UTF8))
                        {
                            var campo=Regex.Match(linea,@"^\s*""(?:path|[0-9]+)""\s+""([^""]+)""",RegexOptions.IgnoreCase);
                            if(campo.Success)bibliotecas.Add(campo.Groups[1].Value.Replace(@"\\",@"\"));
                        }
                    }
                    catch(IOException) { }
                    catch(UnauthorizedAccessException) { }
                }
            }
            foreach(string biblioteca in bibliotecas)
            {
                if(string.IsNullOrWhiteSpace(biblioteca) || !Directory.Exists(biblioteca)) continue;
                string dir=Path.GetFullPath(Path.Combine(biblioteca,"steamapps","common","Recettear"));
                if(File.Exists(Path.Combine(dir,"recettear.exe")) && File.Exists(Path.Combine(dir,"lnkdatas.bin")))
                    candidatas.Add(dir);
            }
            return candidatas;
        }
        internal static string Ubicar(string indicado,bool automatico)
        {
            var rutas=new List<string>();
            if(string.IsNullOrWhiteSpace(indicado))
            {
                rutas.AddRange(Buscar());
                if(rutas.Count==1)return rutas[0];
                if(automatico)throw new InvalidOperationException("Indica la carpeta del juego entre comillas.");
                Console.WriteLine(rutas.Count==0?"No se encontró Recettear en las bibliotecas de Steam.":"Hay más de una copia.");
                for(int i=0;i<rutas.Count;i++) Console.WriteLine("{0}. {1}",i+1,rutas[i]);
                Console.WriteLine("Escribe la ruta de la carpeta del juego"+(rutas.Count>0?" o el número de la lista":"")+".");
                string valor=Console.ReadLine();
                if(string.IsNullOrWhiteSpace(valor))return null;
                int n;
                if(int.TryParse(valor,out n) && n>=1 && n<=rutas.Count)return rutas[n-1];
                indicado=valor;
            }
            string ruta=Path.GetFullPath(indicado.Trim().Trim('"'));
            if(Mismo.Equals(Path.GetFileName(ruta),"recettear.exe"))ruta=Path.GetDirectoryName(ruta);
            if(!Directory.Exists(ruta) || !File.Exists(Path.Combine(ruta,"lnkdatas.bin")))
                throw new DirectoryNotFoundException("La carpeta indicada no contiene el índice de Recettear.");
            return ruta;
        }
        internal static void Cerrado(string juego)
        {
            foreach(string exe in new[]{"recettear","custom"})
            foreach(var proceso in Process.GetProcessesByName(exe))
            using(proceso)
            {
                bool activo=true;
                try
                {
                    activo=Mismo.Equals(Path.GetFullPath(proceso.MainModule.FileName),Path.Combine(juego,exe+".exe"));
                }
                catch(InvalidOperationException) { continue; }
                catch(System.ComponentModel.Win32Exception) { }
                if(activo)throw new InvalidOperationException("Cierra el juego y el configurador antes de continuar.");
            }
        }
    }
}
