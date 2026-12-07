using System;
using System.Collections.Generic;
using System.Text;

namespace whisper
{
    public class FileName
    {

        int[] lol = new int[20];
        public void test()
        {
            for (int i = 0; i < 10; i++)
            {
                lol[i] = i;
            }
            for (int i = 0; i < 10; i++)
            {
                Console.WriteLine(lol[i]);
            }
        }

    }
}
