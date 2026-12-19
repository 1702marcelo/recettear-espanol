using System;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

[assembly: DefaultDllImportSearchPaths(DllImportSearchPath.System32)]

// Subconjunto de la interfaz COM de Media Foundation, en el orden del SDK de Windows.
// Se declaran también las posiciones que no usa el programa para respetar la ABI.
// https://learn.microsoft.com/windows/win32/medfound/tutorial--using-the-sink-writer-to-encode-video
namespace RecettearES
{
    [ComImport, Guid("2cd2d921-c447-44a7-a13c-4adabfc247e3"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IMFAttributes
    {
        void GetItem(); void GetItemType(); void CompareItem(); void Compare();
        void GetUINT32(ref Guid name, out int value);
        void GetUINT64(ref Guid name, out long value);
        void GetDouble(); void GetGUID(ref Guid name, out Guid value);
        void GetStringLength(); void GetStringValue(); void GetAllocatedString();
        void GetBlobSize(); void GetBlob(); void GetAllocatedBlob(); void GetUnknown();
        void SetItem(); void DeleteItem(); void DeleteAllItems();
        void SetUINT32(ref Guid name, int value);
        void SetUINT64(ref Guid name, long value);
        void SetDouble(); void SetGUID(ref Guid name, ref Guid value);
        void SetStringValue(); void SetBlob(); void SetUnknown(); void LockStore();
        void UnlockStore(); void GetCount(); void GetItemByIndex(); void CopyAllItems();
    }
    [ComImport, Guid("44ae0fa8-ea31-4109-8d2e-4cae4997c555"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IMFMediaType
    {
        void GetItem(); void GetItemType(); void CompareItem(); void Compare();
        void GetUINT32(ref Guid name, out int value);
        void GetUINT64(ref Guid name, out long value);
        void GetDouble(); void GetGUID(ref Guid name, out Guid value);
        void GetStringLength(); void GetStringValue(); void GetAllocatedString();
        void GetBlobSize(); void GetBlob(); void GetAllocatedBlob(); void GetUnknown();
        void SetItem(); void DeleteItem(); void DeleteAllItems();
        void SetUINT32(ref Guid name, int value);
        void SetUINT64(ref Guid name, long value);
        void SetDouble(); void SetGUID(ref Guid name, ref Guid value);
        void SetStringValue(); void SetBlob(); void SetUnknown(); void LockStore();
        void UnlockStore(); void GetCount(); void GetItemByIndex(); void CopyAllItems();
    }
    [ComImport, Guid("c40a00f2-b93a-4d80-ae8c-5a1c634f58e4"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IMFSample
    {
        void GetItem(); void GetItemType(); void CompareItem(); void Compare();
        void GetUINT32(ref Guid name, out int value);
        void GetUINT64(ref Guid name, out long value);
        void GetDouble(); void GetGUID(ref Guid name, out Guid value);
        void GetStringLength(); void GetStringValue(); void GetAllocatedString();
        void GetBlobSize(); void GetBlob(); void GetAllocatedBlob(); void GetUnknown();
        void SetItem(); void DeleteItem(); void DeleteAllItems();
        void SetUINT32(ref Guid name, int value);
        void SetUINT64(ref Guid name, long value);
        void SetDouble(); void SetGUID(ref Guid name, ref Guid value);
        void SetStringValue(); void SetBlob(); void SetUnknown(); void LockStore();
        void UnlockStore(); void GetCount(); void GetItemByIndex(); void CopyAllItems();
        void GetSampleFlags(); void SetSampleFlags();
        void GetSampleTime(out long t);
        void SetSampleTime(long t);
        void GetSampleDuration(out long n);
        void SetSampleDuration(long n);
        void GetBufferCount();
        void GetBufferByIndex(int i, out IMFMediaBuffer buffer);
        void ConvertToContiguousBuffer(out IMFMediaBuffer buffer);
        void AddBuffer(IMFMediaBuffer buffer);
    }
    [ComImport, Guid("045FA593-8799-42b8-BC8D-8968C6453507"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IMFMediaBuffer
    {
        void Lock(out IntPtr data, out int max, out int length);
        void Unlock();
        void GetCurrentLength(out int n);
        void SetCurrentLength(int n);
        void GetMaxLength();
    }
    [ComImport, Guid("70ae66f2-c809-4e4f-8915-bdcb406b7993"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IMFSourceReader
    {
        void GetStreamSelection(int stream, out int select);
        void SetStreamSelection(int stream, int select);
        void GetNativeMediaType(int stream, int index, out IMFMediaType type);
        void GetCurrentMediaType(int stream, out IMFMediaType type);
        void SetCurrentMediaType(int stream, IntPtr zero, IMFMediaType type);
        void SetCurrentPosition();
        void ReadSample(int index, int control, out int stream, out int flags, out long time, out IMFSample sample);
    }
    [ComImport, Guid("3137f1cd-fe5e-4805-a5d8-fb477448cb3d"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IMFSinkWriter
    {
        void AddStream(IMFMediaType type, out int stream);
        void SetInputMediaType(int stream, IMFMediaType type, IntPtr zero);
        void BeginWriting();
        void WriteSample(int stream, IMFSample sample);
        void SendStreamTick(int stream, long time);
        void PlaceMarker();
        void NotifyEndOfSegment(int stream);
        void Flush(int stream);
        void FinalizeFile();
    }

    internal static class Multimedia
    {
        // Las bibliotecas proceden de Windows. No se descargan programas ni códecs.
        [DllImport("mfplat.dll", ExactSpelling=true, PreserveSig=false)]
        static extern void MFStartup(int version, int flags);
        [DllImport("mfplat.dll", ExactSpelling=true, PreserveSig=false)]
        static extern void MFShutdown();
        [DllImport("mfplat.dll", ExactSpelling=true, PreserveSig=false)]
        static extern void MFCreateAttributes(out IMFAttributes attrib, int size);
        [DllImport("mfplat.dll", ExactSpelling=true, PreserveSig=false)]
        static extern void MFCreateMediaType(out IMFMediaType media);
        [DllImport("mfreadwrite.dll", ExactSpelling=true, PreserveSig=false, CharSet=CharSet.Unicode)]
        static extern void MFCreateSourceReaderFromURL(string path, IMFAttributes attrib, out IMFSourceReader reader);
        [DllImport("mfreadwrite.dll", ExactSpelling=true, PreserveSig=false, CharSet=CharSet.Unicode)]
        static extern void MFCreateSinkWriterFromURL(string path, IntPtr zero, IMFAttributes attrib, out IMFSinkWriter writer);

        static Guid conversion = new Guid("fb394f3d-ccf1-42ee-bbb3-f9b845d5681d");
        static Guid sinEspera = new Guid("08b845d8-2b74-4afe-9d53-be16d2d5ae4f");
        static Guid tipo = new Guid("48eba18e-f8c9-4687-bf11-0a74c9f96a8f");
        static Guid formato = new Guid("f7e34c9a-42e8-4714-b74b-cb29d72c35e5");
        static Guid tasa = new Guid("20332624-fb0d-4d9e-bd0d-cbf6786c102e");
        static Guid campos = new Guid("e2724bb8-e676-4806-b4b2-a8d6efb44ccd");
        static Guid tamano = new Guid("1652c33d-d6b2-4012-b834-72030849a37d");
        static Guid frecuencia = new Guid("c459a2e8-3d2c-4e44-b132-fee5156c7bb0");
        static Guid aspecto = new Guid("c6376a1e-8d0a-4027-be45-6d9a0ad39bb6");
        static Guid imagen = new Guid("73646976-0000-0010-8000-00aa00389b71");
        static Guid sonido = new Guid("73647561-0000-0010-8000-00aa00389b71");
        static Guid rgb32 = new Guid("00000016-0000-0010-8000-00aa00389b71");
        static Guid wmv3 = new Guid("33564d57-0000-0010-8000-00aa00389b71");

        const int cualquiera = -2;
        static void Liberar(object valor)
        {
            if (valor!=null) Marshal.ReleaseComObject(valor);
        }
        static void Video(IMFMediaType medio, bool comprimir)
        {
            medio.SetGUID(ref tipo,ref imagen);
            Guid codec=comprimir ? wmv3 : rgb32;
            medio.SetGUID(ref formato,ref codec);
            medio.SetUINT32(ref campos,2);
            medio.SetUINT64(ref tamano,(640L<<32)+480);
            medio.SetUINT64(ref frecuencia,(25L<<32)+1);
            medio.SetUINT64(ref aspecto,(1L<<32)+1);
            if (comprimir) medio.SetUINT32(ref tasa,5800000);
        }
        static void Pintar(IMFSample muestra,int pasoFila,int numero,Action<Bitmap,int> pintar)
        {
            IMFMediaBuffer buffer=null;
            try
            {
                muestra.ConvertToContiguousBuffer(out buffer);
                IntPtr inicio;
                int maximo,longitud;
                buffer.Lock(out inicio, out maximo, out longitud);
                try
                {
                    if(Math.Abs(pasoFila)!=2560 || longitud!=640*480*4)
                        throw new InvalidDataException("Formato de imagen imprevisto.");
                    if(pasoFila<0) inicio=IntPtr.Add(inicio,-479*pasoFila);
                    using(var original=new Bitmap(640,480,pasoFila,PixelFormat.Format32bppRgb,inicio))
                        pintar(original,numero);
                }
                finally { buffer.Unlock(); }
            }
            finally { Liberar(buffer); }
        }
        internal static void Convertir(string entrada,string salida,Action<Bitmap,int> pintar,Action<int> avance)
        {
            IMFSourceReader lector=null;
            IMFSinkWriter escritor=null;
            IMFAttributes fuente=null,destino=null;
            IMFMediaType audio=null,video=null,bruto=null,fin=null;
            MFStartup(0x20070,0);
            try
            {
                MFCreateAttributes(out fuente,3);
                fuente.SetUINT32(ref conversion,1);
                MFCreateSourceReaderFromURL(Path.GetFullPath(entrada),fuente,out lector);
                lector.GetCurrentMediaType(0,out audio);
                lector.GetCurrentMediaType(1,out video);
                Guid primero,segundo;
                audio.GetGUID(ref tipo,out primero);
                video.GetGUID(ref tipo,out segundo);
                if(primero!=sonido || segundo!=imagen) throw new InvalidDataException("Pistas inesperadas en la introducción.");
                MFCreateMediaType(out bruto);
                Video(bruto,false);
                lector.SetCurrentMediaType(1,IntPtr.Zero,bruto);
                Liberar(bruto);bruto=null;
                lector.GetCurrentMediaType(1,out bruto);
                // La copia contigua que entrega el lector para esta fuente es RGB de arriba abajo.
                const int pasoFila=640*4;
                if (salida==null)
                {
                    // Lectura previa de los extremos de cada transición, sin volver a codificar.
                    lector.SetStreamSelection(0,0);
                    int indice=0;
                    while (true)
                    {
                        IMFSample cuadro=null;
                        try
                        {
                            int pista,info;
                            long t;
                            lector.ReadSample(1,0,out pista,out info,out t,out cuadro);
                            if ((info&1)!=0) throw new InvalidDataException("Error al preparar la película.");
                            if (cuadro != null) Pintar(cuadro,pasoFila,indice++,pintar);
                            if ((info&2)!=0) break;
                        }
                        finally { Liberar(cuadro); }
                    }
                    if (indice!=3053) throw new InvalidDataException("Duración inesperada de la película.");
                    return;
                }
                MFCreateAttributes(out destino,3);
                destino.SetUINT32(ref sinEspera,1);
                MFCreateSinkWriterFromURL(Path.GetFullPath(salida),IntPtr.Zero,destino,out escritor);
                int pistaAudio,pistaVideo;
                MFCreateMediaType(out fin);
                Video(fin,true);
                escritor.AddStream(audio,out pistaAudio);
                escritor.AddStream(fin,out pistaVideo);
                escritor.SetInputMediaType(pistaAudio,audio,IntPtr.Zero);
                escritor.SetInputMediaType(pistaVideo,bruto,IntPtr.Zero);
                escritor.BeginWriting();
                int cuadros=0,sonidos=0;
                bool finAudio=false,finVideo=false;
                while(!finAudio || !finVideo)
                {
                    IMFSample muestra=null;
                    try
                    {
                        int pista,info;
                        long t;
                        lector.ReadSample(finAudio ? 1 : finVideo ? 0 : cualquiera,0,out pista,out info,out t,out muestra);
                        if((info & 1)!=0) throw new InvalidDataException("Error al leer la película.");
                        if((info & 2)!=0)
                        {
                            if(pista==0) finAudio=true;
                            else finVideo=true;
                        }
                        if(muestra==null) continue;
                        if(pista==0)
                        {
                            escritor.WriteSample(pistaAudio,muestra);
                            sonidos++;
                        }
                        else
                        {
                            Pintar(muestra,pasoFila,cuadros,pintar);
                            escritor.WriteSample(pistaVideo,muestra);
                            cuadros++;
                            if(cuadros%250==0) avance(cuadros);
                        }
                    }
                    finally { Liberar(muestra); }
                }
                escritor.FinalizeFile();
                if(cuadros!=3053 || sonidos!=931) throw new InvalidDataException("Película incompleta.");
                Console.WriteLine("Vídeo listo. {0} fotogramas y {1} bloques de sonido.",cuadros,sonidos);
            }
            finally
            {
                Liberar(escritor);Liberar(lector);
                Liberar(fin);Liberar(bruto);Liberar(video);Liberar(audio);
                Liberar(destino);Liberar(fuente);
                MFShutdown();
            }
        }
    }
}
