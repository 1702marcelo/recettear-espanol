using System;
using System.Runtime.InteropServices;
using System.Text;

namespace RecettearES
{
    // Cambia únicamente los rótulos de la barra nativa en modo ventana.
    internal static class Barra
    {
        [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
        struct Item
        {
            public uint cbSize, fMask, fType, fState, wID;
            public IntPtr hSubMenu, hbmpChecked, hbmpUnchecked, dwItemData;
            public string dwTypeData;
            public uint cch;
            public IntPtr hbmpItem;
        }
        [DllImport("user32.dll")] static extern IntPtr GetMenu(IntPtr ventana);
        [DllImport("user32.dll")] static extern IntPtr GetSubMenu(IntPtr menu,int posicion);
        [DllImport("user32.dll")] static extern int GetMenuItemCount(IntPtr menu);
        [DllImport("user32.dll")] static extern uint GetMenuItemID(IntPtr menu,int posicion);
        [DllImport("user32.dll",CharSet=CharSet.Unicode)]
        static extern bool SetMenuItemInfo(IntPtr menu,uint item,bool posicion,ref Item info);
        [DllImport("user32.dll",CharSet=CharSet.Unicode)]
        static extern int GetMenuString(IntPtr menu,uint item,StringBuilder actual,int n,uint flags);
        [DllImport("user32.dll")] static extern bool DrawMenuBar(IntPtr ventana);

        static bool Poner(IntPtr menu,uint pos,string texto)
        {
            var item=new Item{cbSize=(uint)Marshal.SizeOf(typeof(Item)),fMask=0x40,dwTypeData=texto,cch=(uint)texto.Length};
            if(!SetMenuItemInfo(menu,pos,true,ref item))return false;
            var lectura=new StringBuilder(128);
            return GetMenuString(menu,pos,lectura,lectura.Capacity,0x400)>0 && lectura.ToString()==texto;
        }
        internal static void Traducir(IntPtr ventana)
        {
            IntPtr menu=GetMenu(ventana);
            if(menu==IntPtr.Zero){Console.WriteLine("No hay barra de ventana visible.");return;}
            IntPtr archivo=GetSubMenu(menu,0),ver=GetSubMenu(menu,1),ayuda=GetSubMenu(menu,2);
            if(GetMenuItemCount(menu)!=3 || GetMenuItemCount(archivo)!=3 ||
                GetMenuItemID(archivo,0)!=40003 || GetMenuItemID(archivo,2)!=40002 ||
                GetMenuItemID(ver,0)!=40004 || GetMenuItemID(ayuda,0)!=40010)
            {
                Console.WriteLine("Se conservó una barra de ventana diferente a la prevista.");
                return;
            }
            bool ok=Poner(menu,0,"&Archivo");
            ok&=Poner(archivo,0,"Volver al &título");
            ok&=Poner(archivo,2,"&Salir");
            ok&=Poner(menu,1,"&Ver");
            ok&=Poner(ver,0,"Conservar &proporciones");
            ok&=Poner(ver,1,"&Escala");
            ok&=Poner(menu,2,"A&yuda");
            ok&=Poner(ayuda,0,"&Acerca de...");
            DrawMenuBar(ventana);
            Console.WriteLine(ok?"Verificados los ocho rótulos de la barra de ventana.":"No se pudo traducir toda la barra de la ventana.");
        }
    }
}
