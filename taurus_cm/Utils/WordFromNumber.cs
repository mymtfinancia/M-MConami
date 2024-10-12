namespace taurus_cm.Utils
{
    public class WordFromNumber
    {
        static string[] unidades = { "", "uno", "dos", "tres", "cuatro", "cinco", "seis", "siete", "ocho", "nueve" };
        static string[] especiales = { "diez", "once", "doce", "trece", "catorce", "quince", "dieciséis", "diecisiete", "dieciocho", "diecinueve" };
        static string[] decenas = { "", "diez", "veinte", "treinta", "cuarenta", "cincuenta", "sesenta", "setenta", "ochenta", "noventa" };
        static string[] centenas = { "", "ciento", "doscientos", "trescientos", "cuatrocientos", "quinientos", "seiscientos", "setecientos", "ochocientos", "novecientos" };

        public WordFromNumber() { }

        public static string ConvertirMontoALetras(decimal monto)
        {
            if (monto == 0)
                return "cero";

            string letras = "";

            // Parte entera del monto
            long parteEntera = (long)monto;

            // Parte decimal del monto
            int parteDecimal = (int)((monto - parteEntera) * 100);

            // Convertir la parte entera a letras
            if (parteEntera > 0)
            {
                if (parteEntera == 1)
                    letras += "un córdoba";
                else
                    letras += ConvertirParteEnteraALetras(parteEntera) + " córdobas";
            }

            // Convertir la parte decimal a letras
            if (parteDecimal > 0)
            {
                letras += " con " + ConvertirParteDecimalALetras(parteDecimal) + " centavos";
            }

            return letras.ToUpper();
        }
        private static string ConvertirParteEnteraALetras(long parteEntera)
        {
            if (parteEntera == 100)
                return "cien";

            string letras = "";

            if (parteEntera >= 1000)
            {
                letras += ConvertirParteEnteraALetras(parteEntera / 1000) + " mil ";
                parteEntera %= 1000;
            }

            if (parteEntera >= 100)
            {
                letras += centenas[parteEntera / 100] + " ";
                parteEntera %= 100;
            }

            if (parteEntera >= 20)
            {
                letras += decenas[parteEntera / 10] + " ";
                parteEntera %= 10;
            }

            if (parteEntera >= 10)
            {
                letras += especiales[parteEntera - 10];
                return letras;
            }

            if (parteEntera > 0)
            {
                letras += "y " + unidades[parteEntera];
            }

            return letras;
        }
        private static string ConvertirParteDecimalALetras(int parteDecimal)
        {
            if (parteDecimal >= 20)
            {
                return decenas[parteDecimal / 10] + " y " + unidades[parteDecimal % 10];
            }
            else if (parteDecimal >= 10)
            {
                return especiales[parteDecimal - 10];
            }
            else
            {
                return unidades[parteDecimal];
            }
        }
    }
}
