using Automata.Analyzer.Properties;
using System;
using System.Text;

namespace Automata.Analyzer
{
    public static class Analyzer
    {
        private const int LENGTH_OF_IDENT = 8;
        /// <summary>Слово, которое не может быть идентификатором.</summary>
        private static readonly string[] ReservedWords = { "WITH", "DO", "div", "mod" };

        private const int MIN_INT = -32768;
        private const int MAX_INT = 32767;

        private enum States
        {
            Start, Error, W, I1, T,
            H, Space1, Identifier1, Comma, Space2,
            Dot1, Identifier2, Identifier3, Colon, ClosedSquareBracket1,
            D1, O1, Space3, OpenSquareBracket1, Identifier4,
            FromOneToNine1, Minus1, Zero1, Space4, EqualsSign,
            Identifier5, SingleQuotationMark1, Space6, OpenSquareBracket2, SingleQuotationMark2,
            AnySymbol, Dot2, FromOneToNine2, Minus2, Zero2,
            E, V, D2, M, Identifier6,
            FromOneToNine3, Minus3, Zero3, Numbers, I2,
            O2, ClosedSquareBracket2, Space5, Zero4, FromOneToNine4,
            PlusOrMinus, Finish
        };

        /// <summary>
        /// Разбор цепочки автоматного языка операторов присоединения.
        /// Возвращает таблицы идентификаторов и констант либо описание отказа
        /// с указанием позиции в строке.
        /// </summary>
        public static AnalysisResult Analyze(string input)
        {
            if (input == null)
            {
                throw new ArgumentNullException(nameof(input));
            }

            StringBuilder identifiers = new StringBuilder();
            StringBuilder intConstants = new StringBuilder();
            StringBuilder anyConstants = new StringBuilder();
            int position = 0;

            try
            {
                bool succeeded = Analyze(input, out position, out identifiers, out intConstants, out anyConstants);

                return AnalysisResult.From(succeeded, identifiers, intConstants, anyConstants);
            }
            catch (AnalyzerException failure)
            {
                failure.Position = position;

                return AnalysisResult.FromFailure(failure, position, identifiers, intConstants, anyConstants);
            }
        }

        internal static bool Analyze(
            string str,
            out int currPos,
            out StringBuilder sbForIdents,
            out StringBuilder sbForIntConsts,
            out StringBuilder sbForAnyConsts
            )
        {
            sbForIdents = new StringBuilder();
            sbForIntConsts = new StringBuilder();
            sbForAnyConsts = new StringBuilder();

            int len = str.Length;

            if (len == 0)
            {
                throw new EmptyInputException(Resources.EmptyInputExceptionMessage);
            }
            int counter;

            States state = States.Start;
            char symb;
            currPos = 0;

            int startOfIdent = 0;
            int startOfInt = -1;

            string newLine = Environment.NewLine;

            while (state != States.Finish && state != States.Error)
            {
                symb = str[currPos];

                switch (state)
                {
                    case States.Start:
                        ByReservedWordLetter(symb, out state, States.W, 'W');
                        break;

                    case States.W:
                        ByReservedWordLetter(symb, out state, States.I1, 'I');
                        break;

                    case States.I1:
                        ByReservedWordLetter(symb, out state, States.T, 'T');
                        break;

                    case States.T:
                        ByReservedWordLetter(symb, out state, States.H, 'H');
                        break;

                    case States.H:
                        ByWhSp(symb, out state, States.Space1);
                        break;

                    case States.Space1:
                        {
                            if (ByWhSpAndIdent(symb, out state, States.Space1, States.Identifier1))
                                sbForIdents.Append(symb);
                        }
                        break;

                    case States.Identifier1:
                        {
                            if (char.IsLetterOrDigit(symb) || symb == '_')
                            {
                                state = States.Identifier1;
                                sbForIdents.Append(symb);
                            }
                            else
                            {
                                sbForIdents.Append(newLine);
                                CheckIdent(startOfIdent, ref currPos, sbForIdents, ref state);

                                switch (symb)
                                {
                                    case ' ':
                                        state = States.Space2;
                                        break;

                                    case '.':
                                        state = States.Dot1;
                                        break;

                                    case ',':
                                        state = States.Comma;
                                        break;

                                    default:
                                        throw new StateIdentifier1Exception(Resources.StateIdentifier1ExceptionMessage);
                                }
                            }
                        }
                        break;

                    case States.Comma:
                        {
                            if (ByWhSpAndIdent(symb, out state, States.Comma, States.Identifier1))
                            {
                                sbForIdents.Append(symb);
                                startOfIdent = sbForIdents.Length - 1;
                            }
                        }
                        break;

                    case States.Space2:
                        {
                            switch (symb)
                            {
                                case ' ':
                                    state = States.Space2;
                                    break;
                                case ',':
                                    state = States.Comma;
                                    break;
                                case 'D':
                                    state = States.D1;
                                    break;
                                default:
                                    throw new StateSpace2Exception(Resources.StateSpace2ExceptionMessage);
                            }
                        }
                        break;

                    case States.Dot1:
                        {
                            if (char.IsLetter(symb) || symb == '_')
                            {
                                state = States.Identifier2;
                                sbForIdents.Append(symb);
                                startOfIdent = sbForIdents.Length - 1;
                            }
                            else
                            {
                                throw new WrongIdentifierFirstSymbolException(Resources.WrongIdentifierFirstSymbolExceptionMessage);
                            }
                        }
                        break;

                    case States.Identifier2:
                        {
                            if (char.IsLetterOrDigit(symb) || symb == '_')
                            {
                                state = States.Identifier2;
                                sbForIdents.Append(symb);
                            }
                            else
                            {
                                sbForIdents.Append(newLine);
                                CheckIdent(startOfIdent, ref currPos, sbForIdents, ref state);

                                switch (symb)
                                {
                                    case ' ':
                                        state = States.Space2;
                                        break;
                                    case ',':
                                        state = States.Comma;
                                        break;
                                    default:
                                        throw new StateIdentifier2Exception(Resources.StateIdentifier2ExceptionMessage);
                                }
                            }
                        }
                        break;

                    case States.D1:
                        ByReservedWordLetter(symb, out state, States.O1, 'O');
                        break;

                    case States.O1:
                        ByWhSp(symb, out state, States.Space3);
                        break;

                    case States.Space3:
                        {
                            if (ByWhSpAndIdent(symb, out state, States.Space3, States.Identifier3))
                            {
                                sbForIdents.Append(symb);
                                startOfIdent = sbForIdents.Length - 1;
                            }
                        }
                        break;

                    case States.Identifier3:
                        {
                            if (char.IsLetterOrDigit(symb) || symb == '_')
                            {
                                state = States.Identifier3;
                                sbForIdents.Append(symb);
                            }
                            else
                            {
                                sbForIdents.Append(newLine);
                                CheckIdent(startOfIdent, ref currPos, sbForIdents, ref state);

                                switch (symb)
                                {
                                    case ' ':
                                        state = States.ClosedSquareBracket1;
                                        break;

                                    case ':':
                                        state = States.Colon;
                                        break;

                                    case '[':
                                        state = States.OpenSquareBracket1;
                                        break;

                                    default:
                                        throw new StateIdentifier3Exception(Resources.StateIdentifier3ExceptionMessage);
                                }
                            }
                        }
                        break;

                    case States.Colon:
                        {
                            if (symb == '=')
                            {
                                state = States.EqualsSign;
                            }
                            else
                            {
                                throw new StateColonException(Resources.StateColonExceptionMessage);
                            }
                        }
                        break;

                    case States.ClosedSquareBracket1:
                        {
                            switch (symb)
                            {
                                case ' ':
                                    state = States.ClosedSquareBracket1;

                                    break;
                                case ':':
                                    state = States.Colon;
                                    break;

                                case '[':
                                    state = States.OpenSquareBracket1;
                                    break;

                                default:
                                    throw new StateClosedSquareBracket1Exception(Resources.StateClosedSquareBracket1ExceptionMessage);
                            }
                        }
                        break;

                    case States.OpenSquareBracket1:
                        {
                            counter = ByWhSpIdentAndIntConst(symb, out state, States.OpenSquareBracket1, States.Identifier4, States.FromOneToNine1, States.Minus1, States.Zero1);
                            if (counter > 0)
                            {
                                sbForIdents.Append(symb);
                                startOfIdent = sbForIdents.Length - 1;
                            }
                            else if (counter < 0)
                            {
                                sbForIntConsts.Append(symb);
                                startOfInt = sbForIntConsts.Length - 1;
                            }
                        }
                        break;

                    case States.Identifier4:
                        {
                            if (ByWhSpIdentAndClSqBr(symb, out state, States.Space4, States.Identifier4, States.ClosedSquareBracket1))
                            {
                                sbForIdents.Append(symb);
                            }
                            else
                            {
                                sbForIdents.Append(newLine);
                                CheckIdent(startOfIdent, ref currPos, sbForIdents, ref state);
                            }
                        }
                        break;

                    case States.FromOneToNine1:
                        {
                            if (ByWhSpNumbAndClSqBr(symb, out state, States.Space4, States.FromOneToNine1, States.ClosedSquareBracket1))
                            {
                                sbForIntConsts.Append(symb);
                            }
                            else
                            {
                                sbForIntConsts.Append(newLine);
                                CheckInt(startOfInt, ref currPos, sbForIntConsts, ref state);
                            }
                        }
                        break;

                    case States.Minus1:
                        {
                            ByFromOneToNine(symb, out state, States.FromOneToNine1);
                            sbForIntConsts.Append(symb);
                        }
                        break;

                    case States.Zero1:
                        {
                            sbForIntConsts.Append(newLine);
                            ByWhSpAndClSqBr(symb, out state, States.Space4, States.ClosedSquareBracket1);
                        }
                        break;

                    case States.Space4:
                        ByWhSpAndClSqBr(symb, out state, States.Space4, States.ClosedSquareBracket1);
                        break;

                    case States.EqualsSign:
                        {
                            if (char.IsLetter(symb) || symb == '_')
                            {
                                state = States.Identifier5;
                                sbForIdents.Append(symb);
                                startOfIdent = sbForIdents.Length - 1;
                            }
                            else if (symb == '0')
                            {
                                state = States.Zero2;
                                sbForAnyConsts.Append(symb);
                            }
                            else if (char.IsDigit(symb))
                            {
                                state = States.FromOneToNine2;
                                sbForAnyConsts.Append(symb);
                            }
                            else
                            {
                                switch (symb)
                                {
                                    case ' ':
                                        state = States.EqualsSign;
                                        break;

                                    case '\'':
                                        state = States.SingleQuotationMark1;
                                        sbForAnyConsts.Append(symb);
                                        break;

                                    case '-':
                                        state = States.Minus2;
                                        sbForAnyConsts.Append(symb);
                                        break;

                                    case '.':
                                        state = States.Dot2;
                                        sbForAnyConsts.Append(symb);
                                        break;

                                    default:
                                        throw new StateEqualsSignException(Resources.StateEqualsSignExceptionMessage);
                                }
                            }
                        }
                        break;

                    case States.Identifier5:
                        {
                            if (char.IsLetterOrDigit(symb) || symb == '_')
                            {
                                state = States.Identifier5;
                                sbForIdents.Append(symb);
                            }
                            else
                            {
                                sbForIdents.Append(newLine);
                                CheckIdent(startOfIdent, ref currPos, sbForIdents, ref state);

                                switch (symb)
                                {
                                    case ' ':
                                        state = States.Space6;
                                        break;

                                    case '[':
                                        state = States.OpenSquareBracket2;
                                        break;

                                    case '+':
                                    case '-':
                                    case '*':
                                    case '/':
                                        state = States.EqualsSign;
                                        break;

                                    case ';':
                                        state = States.Finish;
                                        break;

                                    default:
                                        throw new StateIdentifier5Exception(Resources.StateIdentifier5ExceptionMessage);
                                }
                            }
                        }
                        break;

                    case States.SingleQuotationMark1:
                        {
                            sbForAnyConsts.Append(symb);
                            if (symb == '\'')
                            {
                                state = States.SingleQuotationMark2;
                                sbForAnyConsts.Append(newLine);
                            }
                            else
                            {
                                state = States.AnySymbol;
                            }
                        }
                        break;

                    case States.FromOneToNine2:
                        {
                            if (char.IsDigit(symb))
                            {
                                state = States.FromOneToNine2;
                                sbForAnyConsts.Append(symb);
                            }
                            else if (symb == '.')
                            {
                                state = States.Dot2;
                                sbForAnyConsts.Append(symb);
                            }
                            else if (symb == 'e' || symb == 'E')
                            {
                                state = States.E;
                                sbForAnyConsts.Append(symb);
                            }
                            else
                            {
                                switch (symb)
                                {
                                    case ' ':
                                        state = States.Space6;
                                        break;

                                    case '+':
                                    case '-':
                                    case '*':
                                    case '/':
                                        state = States.EqualsSign;
                                        break;

                                    case ';':
                                        state = States.Finish;
                                        break;

                                    default:
                                        throw new StateFromOneToNine2Exception(Resources.StateFromOneToNine2ExceptionMessage);
                                }

                                sbForAnyConsts.Append(newLine);
                            }
                        }
                        break;

                    case States.Minus2:
                        {
                            if (char.IsDigit(symb) && symb != '0')
                            {
                                state = States.FromOneToNine2;
                                sbForAnyConsts.Append(symb);
                            }
                            else switch (symb)
                            {
                                case '.':
                                    state = States.Dot2;
                                    sbForAnyConsts.Append(symb);
                                    break;

                                default:
                                    throw new IsNotOneToNineException(Resources.IsNotOneToNineExceptionMessage);
                            }
                        }
                        break;

                    case States.Zero2:
                        {
                            if (symb == '.')
                            {
                                state = States.Dot2;
                                sbForAnyConsts.Append(symb);
                            }
                            else
                            {
                                switch (symb)
                                {
                                    case ' ':
                                        state = States.Space6;
                                        break;

                                    case '+':
                                    case '-':
                                    case '*':
                                    case '/':
                                        state = States.EqualsSign;
                                        break;

                                    case ';':
                                        state = States.Finish;
                                        break;

                                    default:
                                        throw new StateZero2Exception(Resources.StateZero2ExceptionMessage);
                                }

                                sbForAnyConsts.Append(newLine);
                            }
                        }
                        break;

                    case States.Space6:
                        {
                            switch (symb)
                            {
                                case ' ':
                                    state = States.Space6;
                                    break;

                                case '+':
                                case '-':
                                case '*':
                                case '/':
                                    state = States.EqualsSign;
                                    break;

                                case '[':
                                    state = States.OpenSquareBracket2;
                                    break;

                                case 'd':
                                    state = States.D2;
                                    break;

                                case 'm':
                                    state = States.M;
                                    break;

                                case ';':
                                    state = States.Finish;
                                    break;

                                default:
                                    throw new StateSpace6Exception(Resources.StateSpace6Message);
                            }
                        }
                        break;

                    case States.OpenSquareBracket2:
                        {
                            counter = ByWhSpIdentAndIntConst(symb, out state, States.OpenSquareBracket2, States.Identifier6, States.FromOneToNine3, States.Minus3, States.Zero3);
                            if (counter > 0)
                            {
                                sbForIdents.Append(symb);
                                startOfIdent = sbForIdents.Length - 1;
                            }
                            else if (counter < 0)
                            {
                                sbForIntConsts.Append(symb);
                                startOfInt = sbForIntConsts.Length - 1;
                            }
                        }
                        break;

                    case States.SingleQuotationMark2:
                        {
                            switch (symb)
                            {
                                case ' ':
                                    state = States.SingleQuotationMark2;
                                    break;

                                case ';':
                                    state = States.Finish;
                                    break;

                                default:
                                    throw new StateSingleQuotationMark2Exception(Resources.StateSingleQuotationMark2ExceptionMessage);
                            }
                        }
                        break;

                    case States.AnySymbol:
                        {
                            sbForAnyConsts.Append(symb);
                            if (symb == '\'')
                            {
                                state = States.SingleQuotationMark2;
                                sbForAnyConsts.Append(newLine);
                            }
                            else
                            {
                                state = States.AnySymbol;
                            }
                        }
                        break;

                    case States.Dot2:
                        {
                            if (char.IsDigit(symb))
                            {
                                state = States.Numbers;
                                sbForAnyConsts.Append(symb);
                            }
                            else
                            {
                                switch (symb)
                                {
                                    case 'e':
                                    case 'E':
                                        state = States.E;
                                        sbForAnyConsts.Append(symb);
                                        break;

                                    default:
                                        throw new StateDot2Exception(Resources.StateDot2ExceptionMessage);
                                }
                            }
                        }
                        break;

                    case States.D2:
                        ByReservedWordLetter(symb, out state, States.I2, 'i');
                        break;

                    case States.M:
                        ByReservedWordLetter(symb, out state, States.O2, 'o');
                        break;

                    case States.Identifier6:
                        {
                            if (ByWhSpIdentAndClSqBr(symb, out state, States.Space5, States.Identifier6, States.ClosedSquareBracket2))
                            {
                                sbForIdents.Append(symb);
                            }
                            else
                            {
                                sbForIdents.Append(newLine);
                                CheckIdent(startOfIdent, ref currPos, sbForIdents, ref state);
                            }
                        }
                        break;

                    case States.FromOneToNine3:
                        {
                            if (ByWhSpNumbAndClSqBr(symb, out state, States.Space5, States.FromOneToNine3, States.ClosedSquareBracket2))
                            {
                                sbForIntConsts.Append(symb);
                            }
                            else
                            {
                                sbForIntConsts.Append(newLine);
                                CheckInt(startOfInt, ref currPos, sbForIntConsts, ref state);
                            }
                        }
                        break;

                    case States.Minus3:
                        {
                            ByFromOneToNine(symb, out state, States.FromOneToNine3);
                            sbForIntConsts.Append(symb);
                        }
                        break;

                    case States.Zero3:
                        {
                            sbForIntConsts.Append(newLine);
                            ByWhSpAndClSqBr(symb, out state, States.Space5, States.ClosedSquareBracket2);
                        }
                        break;

                    case States.Numbers:
                        {
                            if (char.IsDigit(symb))
                            {
                                state = States.Numbers;
                                sbForAnyConsts.Append(symb);
                            }
                            else if (symb == 'e' || symb == 'E')
                            {
                                state = States.E;
                                sbForAnyConsts.Append(symb);
                            }
                            else
                            {
                                switch (symb)
                                {
                                    case ' ':
                                        state = States.Space6;
                                        break;

                                    case '+':
                                    case '-':
                                    case '*':
                                    case '/':
                                        state = States.EqualsSign;
                                        break;

                                    case ';':
                                        state = States.Finish;
                                        break;

                                    default:
                                        throw new StateNumbersException(Resources.StateNumbersExceptionMessage);
                                }

                                sbForAnyConsts.Append(newLine);
                            }
                        }
                        break;

                    case States.I2:
                        ByReservedWordLetter(symb, out state, States.V, 'v');
                        break;

                    case States.O2:
                        ByReservedWordLetter(symb, out state, States.V, 'd');
                        break;

                    case States.E:
                        {
                            if (symb == '0')
                            {
                                state = States.Zero4;
                                sbForAnyConsts.Append(symb);
                                sbForAnyConsts.Append(newLine);
                            }
                            else if (char.IsDigit(symb))
                            {
                                state = States.FromOneToNine4;
                                sbForAnyConsts.Append(symb);
                            }
                            else
                            {
                                switch (symb)
                                {
                                    case ' ':
                                        state = States.E;
                                        break;

                                    case '+':
                                    case '-':
                                        state = States.PlusOrMinus;
                                        sbForAnyConsts.Append(symb);
                                        break;

                                    default:
                                        state = States.E;
                                        throw new StateEException(Resources.StateEExceptionMessage);
                                }
                            }
                        }
                        break;

                    case States.V:
                        ByWhSp(symb, out state, States.EqualsSign);
                        break;

                    case States.ClosedSquareBracket2:
                        ByWhSpOpsAndSemicolon(symb, out state, States.Space6, States.EqualsSign, States.Finish);
                        break;

                    case States.Space5:
                        ByWhSpAndClSqBr(symb, out state, States.Space5, States.ClosedSquareBracket2);
                        break;

                    case States.Zero4:
                        ByWhSpOpsAndSemicolon(symb, out state, States.Space6, States.EqualsSign, States.Finish);
                        break;

                    case States.FromOneToNine4:
                        {
                            if (char.IsDigit(symb))
                            {
                                state = States.FromOneToNine4;
                                sbForAnyConsts.Append(symb);
                            }
                            else
                            {
                                switch (symb)
                                {
                                    case ' ':
                                        state = States.Space6;
                                        break;

                                    case '+':
                                    case '-':
                                    case '*':
                                    case '/':
                                        state = States.EqualsSign;
                                        break;

                                    case ';':
                                        state = States.Finish;
                                        break;

                                    default:
                                        throw new StateFromOneToNine4Exception(Resources.StateFromOneToNine4ExceptionMessage);
                                }

                                sbForAnyConsts.Append(newLine);
                            }
                        }
                        break;

                    case States.PlusOrMinus:
                        {
                            if (char.IsDigit(symb) && symb != '0')
                            {
                                state = States.FromOneToNine4;
                                sbForAnyConsts.Append(symb);
                            }
                            else switch (symb)
                            {
                                case ' ':
                                    state = States.PlusOrMinus;
                                    break;

                                default:
                                    throw new IsNotOneToNineException(Resources.IsNotOneToNineExceptionMessage);
                            }
                        }
                        break;
                }

                if (++currPos >= len)
                    break;
            }

            if (str.Length > currPos)
            {
                throw new TrailingInputException(Resources.TrailingInputExceptionMessage);
            }

            return state == States.Finish;
        }

        /// <summary>
        /// Переход по букве ключевого слова: символ должен совпасть с ожидаемой буквой.
        /// </summary>
        private static void ByReservedWordLetter(char symb, out States currentState, States nextState, char expectedLetter)
        {
            if (symb == expectedLetter)
            {
                currentState = nextState;
                return;
            }

            throw new WrongSymbOfResWordException(Resources.WrongSymbOfResWordExceptionMessage);
        }

        /// <summary>
        /// Переход по любому пробельному символу.
        /// </summary>
        private static void ByWhSp(char symb, out States currentState, States nextState)
        {
            if (char.IsWhiteSpace(symb))
            {
                currentState = nextState;
                return;
            }

            throw new IsNotWhSpException(Resources.IsNotWhSpExceptionMessage);
        }

        /// <summary>
        /// Развилка «пробел либо начало идентификатора». Возвращает <see langword="true"/>,
        /// если символ начал идентификатор и его стоит добавить в таблицу.
        /// </summary>
        private static bool ByWhSpAndIdent(char symb, out States currentState, States whitespaceState, States identifierState)
        {
            if (char.IsLetter(symb) || symb == '_')
            {
                currentState = identifierState;
                return true;
            }

            if (char.IsWhiteSpace(symb))
            {
                currentState = whitespaceState;
                return false;
            }

            throw new WrongIdentifierFirstSymbolException(Resources.WrongIdentifierFirstSymbolExceptionMessage);
        }

        /// <summary>
        /// Развилка содержимого индексных скобок левой части: идентификатор,
        /// целая константа, знак или пробел. Знак возврата — таблица, в которую
        /// пойдёт символ: положительный — таблица идентификаторов,
        /// отрицательный — таблица целых констант, ноль — ни одна.
        /// </summary>
        private static int ByWhSpIdentAndIntConst(char symb, out States currentState, States whitespaceState, States identifierState, States nonZeroDigitState, States minusState, States zeroState)
        {
            if (char.IsLetter(symb) || symb == '_')
            {
                currentState = identifierState;
                return 1;
            }

            if (symb == '0')
            {
                currentState = zeroState;
                return -1;
            }

            if (char.IsDigit(symb))
            {
                currentState = nonZeroDigitState;
                return -1;
            }

            switch (symb)
            {
                case ' ':
                    currentState = whitespaceState;
                    break;

                case '-':
                    currentState = minusState;
                    return -1;

                default:
                    throw new IsNotWhSpIdentAndIntConstException(Resources.IsNotWhSpIdentAndIntConstExceptionMessage);
            }

            return 0;
        }

        /// <summary>
        /// Развилка «идентификатор, пробел или закрывающая скобка» внутри индексных скобок.
        /// </summary>
        private static bool ByWhSpIdentAndClSqBr(char symb, out States currentState, States whitespaceState, States valueState, States closedBracketState)
        {
            if (char.IsLetterOrDigit(symb) || symb == '_')
            {
                currentState = valueState;
                return true;
            }

            switch (symb)
            {
                case ' ':
                    currentState = whitespaceState;
                    break;

                case ']':
                    currentState = closedBracketState;
                    break;

                default:
                    throw new IsNotWhSpIdentAndClSqBrException(Resources.IsNotWhSpIdentAndClSqBrExceptionMessage);
            }

            return false;
        }

        /// <summary>
        /// Развилка «цифра, пробел или закрывающая скобка» для целой константы в скобках.
        /// </summary>
        private static bool ByWhSpNumbAndClSqBr(char symb, out States currentState, States whitespaceState, States valueState, States closedBracketState)
        {
            if (char.IsDigit(symb))
            {
                currentState = valueState;
                return true;
            }

            switch (symb)
            {
                case ' ':
                    currentState = whitespaceState;
                    break;

                case ']':
                    currentState = closedBracketState;
                    break;

                default:
                    throw new IsNotWhSpNumbAndClSqBrException(Resources.IsNotWhSpNumbAndClSqBrExceptionMessage);
            }

            return false;
        }

        /// <summary>
        /// Первая цифра целого: нуля среди них быть не может.
        /// </summary>
        private static void ByFromOneToNine(char symb, out States currentState, States digitState)
        {
            if (char.IsDigit(symb) && symb != '0')
            {
                currentState = digitState;
                return;
            }

            throw new IsNotOneToNineException(Resources.IsNotOneToNineExceptionMessage);
        }

        /// <summary>
        /// Развилка «пробел или закрывающая скобка» после целой константы.
        /// </summary>
        private static void ByWhSpAndClSqBr(char symb, out States currentState, States whitespaceState, States closedBracketState)
        {
            switch (symb)
            {
                case ' ':
                    currentState = whitespaceState;
                    break;

                case ']':
                    currentState = closedBracketState;
                    break;

                default:
                    throw new IsNotWhSpAndClSqBrException(Resources.IsNotWhSpAndClSqBrExceptionMessage);
            }
        }

        /// <summary>
        /// Развилка «пробел, арифметическая операция или конец оператора» после
        /// правой части.
        /// </summary>
        private static void ByWhSpOpsAndSemicolon(char symb, out States currentState, States whitespaceState, States operatorState, States finishState)
        {
            switch (symb)
            {
                case ' ':
                    currentState = whitespaceState;
                    break;

                case '+':
                case '-':
                case '*':
                case '/':
                    currentState = operatorState;
                    break;

                case ';':
                    currentState = finishState;
                    break;

                default:
                    throw new IsNotWhSpOrOpsOrSemicolonException(Resources.IsNotWhSpOrOpsOrSemicolonExceptionMessage);
            }
        }

        /// <summary>
        /// Проверка идентификатора по накопителю: длина и совпадение с ключевым словом.
        /// Позиция курсора смещается к началу токена, чтобы указатель встал на него.
        /// </summary>
        private static void CheckIdent(int startOfIdent, ref int pos, StringBuilder sbForIdents, ref States currentState)
        {
            int length = sbForIdents.Length - Environment.NewLine.Length - startOfIdent;
            string ident = sbForIdents.ToString(startOfIdent, length);

            pos -= length;

            if (length > LENGTH_OF_IDENT)
            {
                throw new IdentifierTooLongException(string.Format(Resources.IdentifierTooLongExceptionMessage, LENGTH_OF_IDENT));
            }

            foreach (string reserved in ReservedWords)
            {
                if (ident == reserved)
                {
                    throw new MatchedIdentWithResWordException(string.Format(Resources.MatchedIdentWithResWordExceptionMessage, reserved));
                }
            }

            pos += length;
        }

        /// <summary>
        /// Проверка целой константы из индексных скобок: разбор и диапазон языка.
        /// </summary>
        private static void CheckInt(int startOfInt, ref int pos, StringBuilder sbForIntConsts, ref States currentState)
        {
            int length = sbForIntConsts.Length - Environment.NewLine.Length - startOfInt;

            pos -= length;

            if (!int.TryParse(sbForIntConsts.ToString(startOfInt, length), out int value))
            {
                throw new MalformedIntegerConstantException(Resources.MalformedIntegerConstantExceptionMessage);
            }

            if (value > MAX_INT || value < MIN_INT)
            {
                throw new IntegerConstantOutOfRangeException(
                    string.Format(Resources.IntegerConstantOutOfRangeExceptionMessage, MIN_INT, MAX_INT));
            }

            pos += length;
        }
    }
}
