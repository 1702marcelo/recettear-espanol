using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace RecettearES
{
    internal sealed class Instalacion
    {
        internal const string Copia="Recettear-ES.respaldo";
        const string Indice="archivos.sha256";
        const string Formato="Recettear-ES/1 ";
        readonly string juego,raiz,respaldo;
        // Esta es la lista completa de destinos. Nunca se obtiene de una
        // descarga, de la lista de sumas ni de las instrucciones de texto.
        readonly List<string> archivos=new List<string>();
        readonly Dictionary<string,string> antes=new Dictionary<string,string>();
        readonly Dictionary<string,string> despues=new Dictionary<string,string>();
        string version;

        internal Instalacion(string juego,string raiz)
        {
            this.juego=juego;
            this.raiz=raiz;
            respaldo=Path.Combine(juego,Copia);
            foreach(string id in Manual.Capitulos)archivos.Add(Manual.Archivo(id));
            archivos.AddRange(new[]{"manual/manual.htm","recet_op.wmv","bmpdata.bin","custom.exe"});
        }
        static string NombreCopia(string nombre) {return nombre.Replace('/','_')+".orig";}
        static void Normal(string ruta)
        {
            if((File.GetAttributes(ruta)&FileAttributes.ReparsePoint)!=0)
                throw new IOException("Se encontró un enlace en lugar del archivo o carpeta esperado. "+ruta);
        }
        string EnJuego(string id) {return Path.Combine(juego,id);}
        string EnCopia(string id) {return Path.Combine(respaldo,NombreCopia(id));}
        static void Coincide(string ruta,string suma)
        {
            if(!File.Exists(ruta))throw new FileNotFoundException("Falta el archivo "+ruta);
            Normal(ruta);
            if(Huellas.Archivo(ruta)!=suma)
                throw new InvalidDataException("El archivo tiene un contenido inesperado. "+ruta);
        }
        static void DebeSer(bool valido)
        {
            if(!valido)throw new InvalidDataException("La lista de la copia de seguridad no es válida para esta versión.");
        }
        void ComprobarCarpetas()
        {
            Normal(EnJuego("manual"));
            Normal(EnJuego("manual/data"));
        }
        void ComprobarBase()
        {
            Normal(EnJuego("bin"));
            foreach(var par in Huellas.Original)
                if(!archivos.Contains(par.Key))Coincide(EnJuego(par.Key),par.Value);
        }
        void Originales()
        {
            ComprobarCarpetas();
            ComprobarBase();
            antes.Clear();
            foreach(string id in archivos)
            {
                string ruta=EnJuego(id);
                if(!File.Exists(ruta))throw new FileNotFoundException("Falta "+id+". Verifica los archivos desde Steam.");
                Normal(ruta);
                string suma=Huellas.Archivo(ruta);
                if(Huellas.Original.ContainsKey(id) && Huellas.Original[id]!=suma)
                    throw new InvalidDataException("La instalación no coincide con la edición inglesa 1.108 de Steam. Revisa "+id+".");
                antes.Add(id,suma);
            }
        }
        void ExigirEstado(Dictionary<string,string> esperado)
        {
            foreach(string id in archivos)Coincide(EnJuego(id),esperado[id]);
        }
        void LeerRespaldo()
        {
            ComprobarCarpetas();
            Normal(respaldo);
            string indice=Path.Combine(respaldo,Indice);
            Normal(indice);
            DebeSer(new FileInfo(indice).Length<16384);
            string[] lineas=File.ReadAllLines(indice,Encoding.UTF8);
            DebeSer(lineas.Length==archivos.Count+1 && lineas[0].StartsWith(Formato,StringComparison.Ordinal));
            version=lineas[0].Substring(Formato.Length);
            DebeSer(Regex.IsMatch(version,@"^[0-9]+\.[0-9]+\.[0-9]+$"));
            antes.Clear();despues.Clear();
            for(int j=0;j<archivos.Count;j++)
            {
                string id=archivos[j];
                string[] campos=lineas[j+1].Split(' ');
                DebeSer(campos.Length==3 && campos[2]==id && Regex.IsMatch(campos[0],"^[0-9a-f]{64}$")
                    && Regex.IsMatch(campos[1],"^[0-9a-f]{64}$"));
                if(Huellas.Original.ContainsKey(id))DebeSer(campos[0]==Huellas.Original[id]);
                Coincide(EnCopia(id),campos[0]);
                antes.Add(id,campos[0]);despues.Add(id,campos[1]);
            }
            if(version==Programa.Version)
                DebeSer(despues["custom.exe"]==Interfaz.ConfigES);
        }
        Dictionary<string,string> EstadoActual()
        {
            var presentes=new Dictionary<string,string>();
            foreach(string id in archivos)
            {
                string ruta=EnJuego(id);
                Normal(ruta);
                string hash=Huellas.Archivo(ruta);
                if(hash!=antes[id] && hash!=despues[id])
                    throw new InvalidDataException("Otro programa modificó "+id+". Se conserva ese cambio y el respaldo. Revisa el archivo antes de continuar.");
                presentes.Add(id,hash);
            }
            return presentes;
        }
        int Traducidos(Dictionary<string,string> actual)
        {
            int n=0;
            foreach(string id in archivos)if(actual[id]==despues[id])++n;
            return n;
        }
        internal void Verificar()
        {
            Huellas.VerificarParche(raiz);
            Etiquetas.Validar(juego,raiz);
            Console.WriteLine("Datos del parche y etiquetas de la sesión verificados.");
            if(!Directory.Exists(respaldo))
            {
                Originales();
                Console.WriteLine("Juego sin parche. Se verificó la versión inglesa compatible con esta traducción.");
                return;
            }
            ComprobarBase();
            LeerRespaldo();
            int n=Traducidos(EstadoActual());
            if(n==0)
            {
                Console.WriteLine("Los archivos son los originales. Ejecuta Restaurar.cmd para retirar el respaldo anterior.");
                return;
            }
            if(n!=archivos.Count)throw new InvalidDataException("Faltan partes de la traducción. Usa Restaurar.cmd y vuelve a instalar.");
            Console.WriteLine("Parche {0} instalado. Los {1} archivos en español y los {1} originales del respaldo coinciden con sus sumas SHA-256.",version,n);
        }

        internal void ComprobarSesion()
        {
            if(!Directory.Exists(respaldo))
                throw new InvalidOperationException("Usa Instalar.cmd antes de empezar a jugar en español.");
            Huellas.VerificarParche(raiz);
            ComprobarBase();
            LeerRespaldo();
            if(version!=Programa.Version)throw new InvalidOperationException("Usa la carpeta de la versión instalada. Si actualizaste el parche, revisa el parámetro de Steam.");
            ExigirEstado(despues);
        }
        internal void Jugar(bool desdeSteam=false)
        {
            ComprobarSesion();
            Etiquetas.Jugar(juego,raiz,desdeSteam);
        }

        internal void CrearLectura()
        {
            if (!Directory.Exists(respaldo))
                throw new InvalidOperationException("Instala la traducción antes de crear los documentos de lectura.");
            Huellas.VerificarParche(raiz);
            LeerRespaldo();
            if(version!=Programa.Version)throw new InvalidOperationException("Usa Lectura.cmd del parche instalado.");
            ExigirEstado(despues);
            Console.WriteLine("Leyendo los textos de la instalación en español…");
            Lectura.Crear(juego,raiz);
        }

        void Preparar(string etapa,bool actualizar=false)
        {
            Console.WriteLine("Traduciendo el configurador y verificando las etiquetas de los menús…");
            Etiquetas.Validar(juego,raiz);
            byte[] config=Interfaz.Configurar(File.ReadAllBytes(actualizar?EnCopia("custom.exe"):EnJuego("custom.exe")),raiz);
            File.WriteAllBytes(Path.Combine(etapa,"custom.exe"),config);
            var edicion=new Edicion(juego,actualizar?EnCopia("bmpdata.bin"):EnJuego("bmpdata.bin"));
            Fuente.Ampliar(edicion);
            Textos.Aplicar(edicion,raiz);
            Rotulos.Componer(edicion,raiz);
            if(edicion.cambios.Count!=400)throw new InvalidDataException("Faltan recursos.");
            Console.WriteLine("Empaquetando y comprobando los recursos de la traducción…");
            File.WriteAllBytes(Path.Combine(etapa,"bmpdata.bin"),edicion.Empaquetar());
            var fotos=Pelicula.Crear(actualizar?EnCopia("recet_op.wmv"):EnJuego("recet_op.wmv"),Path.Combine(etapa,"recet_op.wmv"),edicion.cambios["bmp/choushuu.tga"]);
            Console.WriteLine("Preparando el manual en español…");
            Manual.Crear(raiz,juego,etapa,fotos);
        }
        void CrearRespaldo(string etapa)
        {
            // El respaldo se publica completo antes de sustituir ningún archivo.
            string carpeta=Path.Combine(etapa,"originales");
            Directory.CreateDirectory(carpeta);
            var lista=new List<string>{Formato+Programa.Version};
            foreach(string id in archivos)
            {
                string destino=Path.Combine(carpeta,NombreCopia(id));
                File.Copy(EnJuego(id),destino,false);
                Coincide(destino,antes[id]);
                string hash=Huellas.Archivo(Path.Combine(etapa,id));
                despues.Add(id,hash);
                lista.Add(antes[id]+" "+hash+" "+id);
            }
            File.WriteAllLines(Path.Combine(carpeta,Indice),lista,new UTF8Encoding(false));
            Directory.Move(carpeta,respaldo);
            LeerRespaldo();
        }

        // Una sustitución es atómica para un archivo, no para el conjunto. Se
        // guardan los archivos desplazados para poder deshacer el lote en orden
        // inverso. Un corte de energía deja el respaldo completo para Restaurar.
        void Aplicar(string etapa,Dictionary<string,string> inicial,Dictionary<string,string> meta)
        {
            Steam.Cerrado(juego);
            ExigirEstado(inicial);
            string vuelta=Path.Combine(etapa,"vuelta");
            Directory.CreateDirectory(vuelta);
            var hechos=new List<string>();
            try
            {
                foreach(string id in archivos)
                {
                    if(inicial[id]==meta[id])continue;
                    string origen=Path.Combine(etapa,id),destino=EnJuego(id);
                    string copia=Path.Combine(vuelta,NombreCopia(id));
                    Coincide(origen,meta[id]);
                    Coincide(destino,inicial[id]);
                    File.Replace(origen,destino,copia);
                    hechos.Add(id);
                    Coincide(copia,inicial[id]);
                }
                ExigirEstado(meta);
            }
            catch(Exception error)
            {
                Console.WriteLine("Se interrumpió el cambio. Recuperando el estado anterior…");
                bool recuperado=true;
                hechos.Reverse();
                foreach(string id in hechos)
                {
                    try
                    {
                        File.Replace(Path.Combine(vuelta,NombreCopia(id)),EnJuego(id),null);
                        Coincide(EnJuego(id),inicial[id]);
                    }
                    catch(Exception err)
                    {
                        Console.WriteLine("No se pudo recuperar {0}. {1}",id,err.Message);
                        recuperado=false;
                    }
                }
                if(!recuperado)throw new RecuperacionException("Conserva "+etapa+" y "+respaldo+". Usa Restaurar.cmd.",error);
                throw;
            }
        }
        sealed class RecuperacionException : IOException
        {
            internal RecuperacionException(string aviso,Exception e):base(aviso,e){}
        }

        void Limpiar(string etapa)
        {
            // Solo se quitan archivos conocidos de la carpeta temporal creada
            // por esta ejecución. Una carpeta con otros archivos se conserva.
            try
            {
                Normal(etapa);
                foreach(string parte in new[]{"originales","vuelta"})
                {
                    string sub=Path.Combine(etapa,parte);
                    if(!Directory.Exists(sub))continue;
                    Normal(sub);
                    foreach(string id in archivos)File.Delete(Path.Combine(sub,NombreCopia(id)));
                    if(parte=="originales")File.Delete(Path.Combine(sub,Indice));
                    Directory.Delete(sub,false);
                }
                foreach(string id in archivos)
                {
                    string ruta=Path.Combine(etapa,id);
                    if(File.Exists(ruta))File.Delete(ruta);
                }
                foreach(string id in new[]{"manual/data","manual"})
                {
                    string carpeta=Path.Combine(etapa,id);
                    if(Directory.Exists(carpeta))Directory.Delete(carpeta,false);
                }
                Directory.Delete(etapa,false);
            }
            catch(Exception e)
            {
                Console.WriteLine("No se pudo retirar toda la carpeta temporal {0}. {1}",etapa,e.Message);
            }
        }
        static bool Aceptar(bool automatico)
        {
            if(automatico)return true;
            Console.WriteLine("¿Continuar? Escribe S para aceptar o N para cancelar y pulsa Intro.");
            string opcion=(Console.ReadLine()??"").Trim().ToLowerInvariant();
            return opcion=="s" || opcion=="si" || opcion=="sí";
        }
        string NuevaEtapa()
        {
            string ruta=EnJuego(".es-"+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(ruta);
            return ruta;
        }
        // Preparar con los originales antes de retirar la versión anterior.
        // De este modo, un error de composición o del codificador de vídeo
        // deja la instalación activa y sus copias exactamente como estaban.
        void Actualizar()
        {
            string etapa=NuevaEtapa();
            try
            {
                Preparar(etapa,true);
                Steam.Cerrado(juego);
                ComprobarBase();
                ExigirEstado(despues);
                foreach(string id in archivos)Coincide(EnCopia(id),antes[id]);
                Restaurar(true);
                Originales();
                despues.Clear();
                CrearRespaldo(etapa);
                Aplicar(etapa,antes,despues);
                Console.WriteLine("Actualización instalada. Puedes iniciar desde Steam con el parámetro de lanzamiento o usar Jugar.cmd.");
            }
            catch(RecuperacionException){etapa=null;throw;}
            finally {if(etapa!=null)Limpiar(etapa);}
        }
        internal bool Instalar(bool automatico)
        {
            if(Directory.Exists(respaldo))
            {
                Verificar();
                if(Traducidos(EstadoActual())!=archivos.Count)
                    throw new InvalidOperationException("Usa Restaurar.cmd antes de instalar otra vez.");
                if(version==Programa.Version)
                {
                    Console.WriteLine("Esta versión ya está instalada. No hay cambios.");
                    return true;
                }
                if(version!="1.0.0")throw new InvalidOperationException("Usa Restaurar.cmd antes de cambiar de versión.");
                Steam.Cerrado(juego);
                Console.WriteLine("Se actualizará 1.0.0 a "+Programa.Version+" sin tocar partidas ni preferencias.");
                Console.WriteLine("Primero se preparará el nuevo parche. El respaldo original se comprobará antes de cambiar de versión.");
                if(!Aceptar(automatico)){Console.WriteLine("Actualización cancelada.");return false;}
                Actualizar();
                return true;
            }
            Steam.Cerrado(juego);
            Huellas.VerificarParche(raiz);
            Originales();
            Console.WriteLine("Se traducirán los recursos, el configurador, la introducción y el manual.");
            Console.WriteLine("Jugar.cmd o la opción de Steam traducirán las etiquetas de cada sesión en memoria.");
            Console.WriteLine("El archivo recettear.exe se conserva intacto.");
            Console.WriteLine("Los originales se conservarán en {0}. Las partidas y los ajustes se mantienen.",Copia);
            if(!Aceptar(automatico)){Console.WriteLine("Instalación cancelada.");return false;}
            string etapa=NuevaEtapa();
            try
            {
                Preparar(etapa);
                Console.WriteLine("Creando y verificando la copia de seguridad…");
                Steam.Cerrado(juego);
                ComprobarBase();
                ExigirEstado(antes);
                CrearRespaldo(etapa);
                Console.WriteLine("Instalando y comprobando el resultado…");
                Aplicar(etapa,antes,despues);
                Console.WriteLine("Parche instalado. Mantén la edición inglesa en Steam y usa Jugar.cmd o el parámetro de lanzamiento.");
                Console.WriteLine("Puedes consultar manual\\manual.htm en la carpeta del juego.");
                Console.WriteLine("Lectura.cmd crea documentos opcionales para consultar con un lector de pantalla.");
            }
            catch(RecuperacionException){etapa=null;throw;}
            finally {if(etapa!=null)Limpiar(etapa);}
            return true;
        }
        internal void Restaurar(bool automatico)
        {
            if(!Directory.Exists(respaldo))
            {
                Originales();
                Console.WriteLine("El juego ya tiene los archivos originales. No hay cambios.");
                return;
            }
            Steam.Cerrado(juego);
            LeerRespaldo();
            var actual=EstadoActual();
            Console.WriteLine("Se quitará el parche {0} y se restaurarán los originales comprobados. Se mantendrán las partidas y los ajustes.",version);
            if(!Aceptar(automatico)){Console.WriteLine("Restauración cancelada.");return;}
            string etapa=NuevaEtapa();
            try
            {
                Directory.CreateDirectory(Path.Combine(etapa,"manual","data"));
                foreach(string id in archivos)
                    if(antes[id]!=actual[id])File.Copy(EnCopia(id),Path.Combine(etapa,id),false);
                Aplicar(etapa,actual,antes);
                // Retirar el respaldo solo después de verificar todos los originales.
                Directory.Move(respaldo,Path.Combine(etapa,"originales"));
                Console.WriteLine("Recettear volvió a su estado original. Se verificaron los {0} archivos.",archivos.Count);
            }
            catch(RecuperacionException){etapa=null;throw;}
            finally {if(etapa!=null)Limpiar(etapa);}
        }
    }
}
