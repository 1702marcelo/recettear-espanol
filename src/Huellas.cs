using System;
using System.IO;
using System.Collections.Generic;
using System.Security.Cryptography;

namespace RecettearES
{
    internal static class Huellas
    {
        internal static readonly Dictionary<string,string> Original=new Dictionary<string,string>(StringComparer.Ordinal)
        {
            {"recettear.exe","079b5b679f1d363ea3dcfe4ec931ceb6d9e4b4a288926ffc8abb5814e80392b4"},
            {"custom.exe","ef38d7b23d6a9d949eba1e1a50873b6180b32e18820e62339d2c8ea0e9aa5f08"},
            {"bmpdata.bin","3fccf70c0fc64f110d2a7094c7d6fce4d081bfef7ee8268eefdf8a915cc6556c"},
            {"recet_op.wmv","2655e1986118c70c9461ee3628de9aae47a70886c3e947a474be6d132c6ff781"},
            {"lnkdatas.bin","6c5b93cf7a68be348f76435dd529eb822ca923b3b9d2da4c0b04d157d3a847c5"},
            {"bin/data000.bin","fa9a7a2cbd72a56283c39c3a8c36817598984db6fe7752d86ee39e90580d6880"},
            {"bin/data001.bin","ccec4a4c3d92a5bdb2e056580cc20bea056d4d929e8851537d19e98bf700fd3f"},
            {"bin/data002.bin","881c22b03a3b72edfa06fc6cd9840f2feaa452426cfe3de7d3542db943a0b354"},
            {"bin/data003.bin","bc3f058db1bcad809e66210115cc6884ffaceba293fad721007e046abdd5ac59"},
            {"bin/data004.bin","e8ed89c98a704913a7173c0b42ceda3404b5c197ec728f86245ebd8669925299"},
            {"bin/data005.bin","0dce35920aaf6a34c46067833a03e90dc0dadad3b8e5865e73e484f8cac29fad"},
            {"bin/data006.bin","456939a07ad4984951d683c2e3434b70c05ae759bce02ef12c6f51e90f92aac8"},
            {"bin/data007.bin","00908938cad1fc65206d64bf18670ee88398cc3fc594d043a16d94d2ca2c9246"},
            {"bin/data008.bin","53e49acb0d8d5f3fb8a2a2019f0819e6947caea0280fff4acea7ae76cfbe78b5"},
            {"bin/data009.bin","e05bfb772a5bf404a43580462ab0a13b010cdf5f0eb83af299e4cc8af2ed2586"},
            {"bin/data010.bin","8d16e7fe0177fde542346effbe06dff30be52edb957e9c040f238d749bca3bed"},
            {"bin/data011.bin","52d332930f553a079b57851f6355b46b566b1794cf2940ab9213c0edf309d900"},
        };
        internal static void VerificarParche(string raiz)
        {
            // Solo se leen las rutas previstas. La lista de sumas no define
            // nombres de destino y no concede acceso a otras carpetas.
            var lista=new HashSet<string>(File.ReadAllLines(Path.Combine(raiz,"datos.sha256")));
            var archivos=new List<string>{Path.Combine(raiz,"Manual.html"),Path.Combine(raiz,"Escenas.txt")};
            foreach(string sub in new[]{"rotulos","texto/iv","texto/kyaku","texto/data","texto/tablas","texto/interfaz"})
                archivos.AddRange(Directory.GetFiles(Path.Combine(raiz,sub),"*.txt"));
            foreach(string ruta in archivos)
            {
                string nombre=ruta.Substring(raiz.Length).TrimStart('\\','/').Replace('\\','/');
                if(!lista.Remove(Archivo(ruta)+"  "+nombre))
                    throw new InvalidDataException("Datos distintos de los publicados. Vuelve a extraer el ZIP. Archivo "+nombre);
            }
            if(lista.Count>0 || archivos.Count!=260)
                throw new InvalidDataException("Faltan datos de la traducción. Extrae el ZIP completo.");
        }
        static string Hex(byte[] suma)
        {
            return BitConverter.ToString(suma).Replace("-","").ToLowerInvariant();
        }
        internal static string Archivo(string archivo)
        {
            using(var s=File.OpenRead(archivo))
            using(var sha=SHA256.Create())return Hex(sha.ComputeHash(s));
        }
        internal static string Datos(byte[] datos)
        {
            using(var sha=SHA256.Create())return Hex(sha.ComputeHash(datos));
        }
        internal static void Comprobar(byte[] datos,string esperado,string nombre)
        {
            if(Datos(datos)!=esperado)
                throw new InvalidDataException("La suma SHA-256 no coincide para "+nombre+".");
        }
    }
}
