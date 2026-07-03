using Ph.BasePackage.Helpers;

namespace Ph.Tests.BasePackage.Helpers
{
    [TestClass()]
    public class StringHelperTests
    {
        /// <summary>
        /// Entity encoding of a string to HTML entity codes
        /// </summary>
        [TestMethod()]
        [DataRow("test@example.com", "&#116;&#101;&#115;&#116;&#64;&#101;&#120;&#97;&#109;&#112;&#108;&#101;&#46;&#99;&#111;&#109;")]
        [DataRow("hairy!badger.&!@example.com", "&#104;&#97;&#105;&#114;&#121;&#33;&#98;&#97;&#100;&#103;&#101;&#114;&#46;&#38;&#33;&#64;&#101;&#120;&#97;&#109;&#112;&#108;&#101;&#46;&#99;&#111;&#109;")]
        public void EntityEncodeStringTest(string value, string expected)
        {
            var encoded = StringHelper.EntityEncodeString(value).ToString();
            Assert.AreEqual(expected, encoded);
        }

        /// <summary>
        /// Changes a sentence to Title Case
        /// </summary>
        [TestMethod()]
        [DataRow("hello world", "Hello World")]
        [DataRow("I love to RAF bananas", "I Love To RAF Bananas")]
        [DataRow("23 cheese fish!", "23 Cheese Fish!")]
        [DataRow("what.is the banana?", "What.Is The Banana?")]
        public void ToTitleCaseTest(string value, string expected)
        {
            Assert.AreEqual(expected, StringHelper.ToTitleCase(value));
        }

        /// <summary>
        /// Changes an upper case sentence to Title Case using overload
        /// </summary>
        [TestMethod()]
        [DataRow("HELLO WORLD!", "Hello World!")]
        [DataRow("I love to RAF bananas", "I Love To Raf Bananas")]
        public void ToTitleCaseUpperTest(string value, string expected)
        {
            Assert.AreEqual(expected, StringHelper.ToTitleCase(value, ignoreAllCaps: true));
        }

        /// <summary>
        /// Changes a CSV string of numbers to a list of integers
        /// </summary>
        [TestMethod()]
        public void ToIntCsvListTest()
        {
            var oneToSixRange = Enumerable.Range(1, 6).ToList();

            CollectionAssert.AreEqual(oneToSixRange, StringHelper.ToIntCsvList("1,2,3,4,5,6").ToList());

            CollectionAssert.AreEqual(oneToSixRange, StringHelper.ToIntCsvList("1, 2, 3,  4, 5, 6 ").ToList());

            CollectionAssert.AreEqual(oneToSixRange, StringHelper.ToIntCsvList("1| 2| 3|  4| 5| 6 ", '|').ToList());

            CollectionAssert.AreEqual(oneToSixRange, StringHelper.ToIntCsvList("1,2,3,4,x,5,6").ToList());

            CollectionAssert.AreEqual(oneToSixRange, StringHelper.ToIntCsvList("1,2.0,3,4,5,6").ToList());
        }

        /// <summary>
        /// Changes a CSV string of numbers to a list of integers
        /// </summary>
        [TestMethod()]
        public void ToIntCsvList_DefaultOnFail()
        {
            var oneToSixRange = Enumerable.Range(1, 6).ToList();

            oneToSixRange.Add(0);

            CollectionAssert.AreEqual(oneToSixRange, StringHelper.ToIntCsvList("1,2,3,4,5,6,X", addDefaultOnFail: true).ToList());

            CollectionAssert.AreEqual(oneToSixRange, StringHelper.ToIntCsvList("1, 2, 3,  4, 5, 6 ,X", addDefaultOnFail: true).ToList());

            CollectionAssert.AreEqual(oneToSixRange, StringHelper.ToIntCsvList("1| 2| 3|  4| 5| 6 | X ", '|', addDefaultOnFail: true).ToList());

            CollectionAssert.AreEqual(oneToSixRange, StringHelper.ToIntCsvList("1,2.0,3,4,5,6,XXXX", addDefaultOnFail: true).ToList());
        }

        [TestMethod()]
        public void ToStringCsvListTest()
        {
            List<string> values = ["the", "quick", "brown", "fox"];

            CollectionAssert.AreEqual(values, StringHelper.ToStringCsvList("the,quick,brown,fox").ToList());

            CollectionAssert.AreEqual(values, StringHelper.ToStringCsvList("the quick brown fox", separator: ' ').ToList());
        }

        [TestMethod()]
        [DataRow("helloWorld", "hello World")]
        [DataRow("iLoveBananas", "i Love Bananas")]
        [DataRow("23fishAreBad", "23fish Are Bad")]
        [DataRow("we love fish", "we love fish")]
        [DataRow("weLoveFish", "we Love Fish")]
        public void SplitCamelCaseStringTest(string value, string expected)
        {
            Assert.AreEqual(expected, StringHelper.SplitCamelCaseString(value));
        }

        [TestMethod()]
        [DataRow("This is\nSome Text", "<p>This is<br>Some Text</p>")]
        [DataRow("This is\n\nSome Text", "<p>This is</p>\n<p>Some Text</p>")]
        [DataRow("This is\n\nSome Text\n", "<p>This is</p>\n<p>Some Text</p>")]
        [DataRow("I Love Bananas\nI eat bananas!", "<p>I Love Bananas<br>I eat bananas!</p>")]
        [DataRow("I Love Bananas\nI eat bananas!\n", "<p>I Love Bananas<br>I eat bananas!</p>")]
        [DataRow("I Love Bananas\nI eat bananas!\nI eat them all day!", "<p>I Love Bananas<br>I eat bananas!<br>I eat them all day!</p>")]
        public void ConvertToHtmlParagraphsTest(string value, string expected)
        {
            Assert.AreEqual(expected, StringHelper.ConvertToHtmlParagraphs(value));
        }

        [TestMethod()]
        [DataRow("Daniel Booth", "Daniel")]
        [DataRow("Daniel", "Daniel")]
        [DataRow("Daniel Likes Bananas", "Daniel")]
        [DataRow("Daniel banana ", "Daniel")]
        [DataRow(" Daniel  banana ", "Daniel")]
        [DataRow("", "")]
        [DataRow(null, "")]
        public void GetFirstWordTest(string value, string expected)
        {
            string firstWord = StringHelper.GetFirstWord(value);

            Assert.AreEqual(expected, firstWord);
        }

        [TestMethod()]
        [DataRow("The quick brown fox! Eats lots    of bananas", "The quick brown fox! Eats lots of bananas")]
        [DataRow("    I love    to.Eat fish!!! ", "I love to.Eat fish!!!")]
        [DataRow("The world\n\nis a  strange\r  place  ", "The world is a strange place")]
        [DataRow(null, "")]
        public void CompactWhitespaceTest(string value, string expected)
        {
            string compacted = StringHelper.CompactWhitespace(value);

            Assert.AreEqual(expected, compacted);
        }

        [TestMethod()]
        [DataRow("I love to eat bananas!", "strong", 0, 1, "<strong>I</strong> love to eat bananas!")]
        [DataRow("I love to eat bananas!", "strong", 0, 2, "<strong>I love</strong> to eat bananas!")]
        [DataRow("I love to eat bananas!", "strong", 1, 1, "I <strong>love</strong> to eat bananas!")]
        [DataRow("I love to eat bananas!", "span", 1, 1, "I <span>love</span> to eat bananas!")]
        [DataRow("I love to eat bananas!", "span", 1, 10, "I <span>love to eat bananas!</span>")]
        [DataRow("Bananas!", "div", 0, 1, "<div>Bananas!</div>")]
        [DataRow("Bananas!", "div", 2, 1, "Bananas!")]
        [DataRow("I love to eat bananas!", "strong", -1, -1, "I love to eat bananas!")]
        public void WrapWordsWithTagTest(string text, string tag, int start, int wordCount, string expected)
        {
            var result = StringHelper.WrapWordsWithTag(text, tag, start, wordCount);

            Assert.AreEqual(expected, result.ToString());
        }

        [TestMethod()]
        [DataRow("I\n love\r\n bananas!\n", "I love bananas!")]
        public void NormaliseLinebreak(string text, string expected)
        {
            var result = StringHelper.NormaliseLinebreaks(text);

            Assert.AreEqual(expected, result.ToString());
        }

        [TestMethod()]
        [DataRow("A big bad apple went into the Apple store and bought a big apple. The apple it bought was a very tasty Apple ipad.")]
        public void FrequentWords(string input)
        {
            string[] expected = ["apple", "bought", "big"];

            var results = StringHelper.MostFrequentWords(input, 3).ToArray();

            CollectionAssert.AreEqual(expected, results);
        }

        [TestMethod()]
        [DataRow("The ripe banana is a happy banana! It ripens in the sun but the sun is always shining in the sky on every banana that is happy and ripe. I love my happy banana!")]
        public void FrequentWords_Two(string input)
        {
            string[] expected = ["banana", "happy", "ripe"];

            var results = StringHelper.MostFrequentWords(input, 3).ToArray();

            CollectionAssert.AreEqual(expected, results);
        }

        [TestMethod()]
        [DataRow("The ripe Banana is a happy banana! It ripens in the sun but the sun is always shining in the sky on every banana that is happy and ripe. I love my HAPPY Banana Sky!")]
        public void WordFrequency(string input)
        {
            Dictionary<string, int> expected = new()
            {
                { "ripe", 2 },
                { "banana", 4 },
                { "happy", 3 },
                { "it", 1 },
                { "ripens", 1 },
                { "sun", 2 },
                { "always", 1 },
                { "shining", 1 },
                { "sky", 2 },
                { "every", 1 },
                { "love", 1 },
                { "my", 1 }
            };

            var results = StringHelper.CalculateWordFrequency(input);

            CollectionAssert.AreEqual(expected, results);
        }

        [TestMethod()]
        [DataRow("The quick, brown Fox jumped over the lazy dog's leg.    But did he? We are not\nsure if he did, or not?")]
        public void SplitIntoWords(string input)
        {
            string[] expected = ["the", "quick", "brown", "fox", "jumped", "over", "the", "lazy", "dog's", "leg", "but", "did", "he", "we", "are", "not", "sure", "if", "he", "did", "or", "not"];

            var results = StringHelper.SplitIntoWords(input);

            CollectionAssert.AreEqual(expected, results.ToArray());
        }

        [TestMethod()]
        [DataRow(" Crab sticks on the sticky lawn? The Bootle smells. What on Earth is that!?")]
        public void SplitIntoWords_Alternative(string input)
        {
            string[] expected = ["crab", "sticks", "on", "the", "sticky", "lawn", "the", "bootle", "smells", "what", "on", "earth", "is", "that"];

            var results = StringHelper.SplitIntoWords(input);

            CollectionAssert.AreEqual(expected, results.ToArray());
        }

        [TestMethod()]
        [DataRow("The quick, brown Fox  opening  jumped on the lazy dog's leg.    But did he? We are not\nsure if he did, or not?")]
        public void SplitIntoWords_RemoveStopWords(string input)
        {
            string[] expected = ["quick", "brown", "fox", "jumped", "lazy", "dog's", "leg", "did", "he", "we", "are", "sure", "if", "he", "did"];

            var results = StringHelper.SplitIntoWords(input, removeStopWords: true);

            CollectionAssert.AreEqual(expected, results.ToArray());
        }

        [TestMethod()]
        [DataRow("<p>Chicago, the <a href=\"/chicago/page.html\" target=\"_blank\">pulsating heart</a> of the Midwest</p><p>The majestic <a rel=\"noopener\" href=\"https://en.wikipedia.org/wiki/John_Hancock_Center\" target=\"_blank\">John Hancock Center</a>, create a backdrop <img src=\"/media/anyje4no/park.jpg?rmode=max&amp;width=765&amp;height=519\" alt=\"Park\" width=\"765\" height=\"519\"> and <img src=\"https://www.example.com/image.png\"> hello world.</p>",
        "<p>Chicago, the <a href=\"https://www.example.com/chicago/page.html\" target=\"_blank\">pulsating heart</a> of the Midwest</p><p>The majestic <a rel=\"noopener\" href=\"https://en.wikipedia.org/wiki/John_Hancock_Center\" target=\"_blank\">John Hancock Center</a>, create a backdrop <img src=\"https://www.example.com/media/anyje4no/park.jpg?rmode=max&amp;width=765&amp;height=519\" alt=\"Park\" width=\"765\" height=\"519\"> and <img src=\"https://www.example.com/image.png\"> hello world.</p>")]
        [DataRow("<p>Hello</p><a href='/relative/path/page.html'>Hello World</a><p><img src='/media/image.png'></p>", "<p>Hello</p><a href='https://www.example.com/relative/path/page.html'>Hello World</a><p><img src='https://www.example.com/media/image.png'></p>")]
        public void ReplaceRelativeLinksWithAbsolute(string input, string expectedOutput)
        {
            Uri baseUrl = new("https://www.example.com");

            string output = StringHelper.ReplaceRelativeLinksWithAbsolute(input, baseUrl);

            Assert.AreEqual(expectedOutput, output);
        }

        [TestMethod()]
        [DataRow("The quick Brown fox! is a Fox fox fox, brown!\n")]
        public void CalculateWordFrequency(string input)
        {
            var expected = new Dictionary<string, int>()
            {
                { "quick", 1 },
                { "brown", 2 },
                { "fox", 4 }
            };

            var results = StringHelper.CalculateWordFrequency(input);

            CollectionAssert.AreEqual(expected, results.ToArray());
        }


        [TestMethod()]
        [DataRow("this is a top secret string", "this***********************")]
        [DataRow("hello", "hell*")]
        [DataRow("", "")]
        [DataRow(null, "")]
        public void RedcatStringTests(string input, string expectedOutput)
        {
            Assert.AreEqual(expectedOutput, StringHelper.RedactString(input));
        }

        /// <summary>
        /// Tests the ParseByCase method with various inputs and insert characters.
        /// </summary>
        /// <param name="input">The input string to parse.</param>
        /// <param name="insert">The character to insert.</param>
        /// <param name="expected">The expected output string.</param>
        /// <summary>
        [TestMethod]
        [DataRow(null, ' ', "")]
        [DataRow("", ' ', "")]
        [DataRow("helloWorld", ' ', "hello World")]
        [DataRow("HelloWorld", ' ', "Hello World")]
        [DataRow("helloWorldTest", ' ', "hello World Test")]
        [DataRow("helloworld", ' ', "helloworld")]
        [DataRow("Hello", ' ', "Hello")]
        [DataRow("H", ' ', "H")]
        [DataRow("helloWorld", '-', "hello-World")]
        [DataRow("helloWorldTest", '_', "hello_World_Test")]
        [DataRow("XMLHttpRequest", ' ', "XML Http Request")]
        [DataRow("already Separated", ' ', "already Separated")]
        [DataRow("noChangeHere", ' ', "no Change Here")]
        [DataRow("JSONDataAPI", ' ', "JSON Data API")]
        [DataRow("helloWORLD", ' ', "hello WORLD")]
        [DataRow("hello World", ' ', "hello World")] // Space already present
        [DataRow("helloWorld123", ' ', "hello World123")]
        [DataRow("HELLOWORLD", ' ', "HELLOWORLD")]
        [DataRow("HTTPRequest", ' ', "HTTP Request")]
        [DataRow("JSONParser", ' ', "JSON Parser")]
        [DataRow("ParseXMLData", ' ', "Parse XML Data")]
        public void ParseByCase_VariousInputs_ReturnsExpected(string input, char insert, string expected)
        {
            // Act
            string result = StringHelper.ParseByCase(input, insert);

            // Assert
            Assert.AreEqual(expected, result);
        }

        /// <summary>
        /// Tests the ParseByCase method using the default insert character (space).
        /// </summary>
        /// <param name="input">The input string to parse.</param>
        /// <param name="expected">The expected output string.</param>
        [TestMethod]
        [DataRow(null, "")]
        [DataRow("", "")]
        [DataRow("helloWorld", "hello World")]
        [DataRow("HelloWorld", "Hello World")]
        [DataRow("helloWorldTest", "hello World Test")]
        [DataRow("helloworld", "helloworld")]
        [DataRow("Hello", "Hello")]
        [DataRow("H", "H")]
        [DataRow("XMLHttpRequest", "XML Http Request")]
        [DataRow("already Separated", "already Separated")]
        [DataRow("noChangeHere", "no Change Here")]
        [DataRow("JSONDataAPI", "JSON Data API")]
        [DataRow("helloWORLD", "hello WORLD")]
        [DataRow("hello World", "hello World")] // Space already present
        [DataRow("helloWorld123", "hello World123")]
        [DataRow("HELLOWORLD", "HELLOWORLD")]
        [DataRow("HTTPRequest", "HTTP Request")]
        [DataRow("JSONParser", "JSON Parser")]
        [DataRow("ParseXMLData", "Parse XML Data")]
        public void ParseByCase_DefaultInsert_ReturnsExpected(string input, string expected)
        {
            // Act
            string result = StringHelper.ParseByCase(input);

            // Assert
            Assert.AreEqual(expected, result);
        }

        /// <summary>
        /// Tests the ParseByCase method with insert character at the beginning.
        /// </summary>
        [TestMethod]
        public void ParseByCase_InsertAtBeginning_ReturnsExpected()
        {
            // Arrange
            string input = "HelloWorld";
            char insert = '-';
            string expected = "Hello-World";

            // Act
            string result = StringHelper.ParseByCase(input, insert);

            // Assert
            Assert.AreEqual(expected, result);
        }

        /// <summary>
        /// Tests the ParseByCase method with strings containing non-alphabetic characters.
        /// </summary>
        [TestMethod]
        [DataRow("helloWorld!", ' ', "hello World!")]
        [DataRow("hello@World", '@', "hello@World")]
        [DataRow("hello#World", '#', "hello#World")]
        [DataRow("helloWorld123", ' ', "hello World123")]
        [DataRow("helloWorld_Test", '_', "hello_World_Test")]
        public void ParseByCase_NonAlphabeticCharacters_ReturnsExpected(string input, char insert, string expected)
        {
            // Act
            string result = StringHelper.ParseByCase(input, insert);

            // Assert
            Assert.AreEqual(expected, result);
        }

        /// <summary>
        /// Tests the ParseByCase method with strings starting with an uppercase letter.
        /// </summary>
        [TestMethod]
        [DataRow("HelloWorld", ' ', "Hello World")]
        [DataRow("HelloWorldTest", ' ', "Hello World Test")]
        [DataRow("Helloworld", ' ', "Helloworld")]
        public void ParseByCase_StartsWithUppercase_ReturnsExpected(string input, char insert, string expected)
        {
            // Act
            string result = StringHelper.ParseByCase(input, insert);

            // Assert
            Assert.AreEqual(expected, result);
        }

        /// <summary>
        /// Tests the ParseByCase method with strings containing consecutive uppercase letters.
        /// </summary>
        [TestMethod]
        [DataRow("HTTPRequest", ' ', "HTTP Request")]
        [DataRow("JSONParser", ' ', "JSON Parser")]
        [DataRow("XMLHttpRequest", ' ', "XML Http Request")]
        [DataRow("ParseXMLData", ' ', "Parse XML Data")]
        public void ParseByCase_ConsecutiveUppercaseLetters_ReturnsExpected(string input, char insert, string expected)
        {
            // Act
            string result = StringHelper.ParseByCase(input, insert);

            // Assert
            Assert.AreEqual(expected, result);
        }

        /// <summary>
        /// Tests the ParseByCase method with single character inputs.
        /// </summary>
        [TestMethod]
        [DataRow("A", ' ', "A")]
        [DataRow("a", ' ', "a")]
        public void ParseByCase_SingleCharacter_ReturnsExpected(string input, char insert, string expected)
        {
            // Act
            string result = StringHelper.ParseByCase(input, insert);

            // Assert
            Assert.AreEqual(expected, result);
        }

        /// <summary>
        /// Tests the ParseByCase method with strings containing no lowercase before uppercase.
        /// </summary>
        [TestMethod]
        [DataRow("ABCDEF", ' ', "ABCDEF")]
        [DataRow("XYZ", '-', "XYZ")]
        public void ParseByCase_NoLowercaseBeforeUppercase_ReturnsExpected(string input, char insert, string expected)
        {
            // Act
            string result = StringHelper.ParseByCase(input, insert);

            // Assert
            Assert.AreEqual(expected, result);
        }

        /// <summary>
        /// Tests the ParseByCase method with multiple insertions required.
        /// </summary>
        [TestMethod]
        public void ParseByCase_MultipleInsertions_ReturnsExpected()
        {
            // Arrange
            string input = "ThisIsATestString";
            char insert = ' ';
            string expected = "This Is A Test String";

            // Act
            string result = StringHelper.ParseByCase(input, insert);

            // Assert
            Assert.AreEqual(expected, result);
        }

        /// <summary>
        /// Tests the ParseByCase method with insert character not being a space.
        /// </summary>
        [TestMethod]
        public void ParseByCase_CustomInsertCharacter_ReturnsExpected()
        {
            // Arrange
            string input = "helloWorldTest";
            char insert = '_';
            string expected = "hello_World_Test";

            // Act
            string result = StringHelper.ParseByCase(input, insert);

            // Assert
            Assert.AreEqual(expected, result);
        }

        /// <summary>
        /// Test the normalization of whitespace
        /// </summary>
        [TestMethod]
        [DataRow(null, "")]
        [DataRow("", "")]
        [DataRow("   ", "")]
        [DataRow("\t\n\r", "")]
        [DataRow("Hello World", "HelloWorld")]
        [DataRow("  Leading and trailing  ", "Leadingandtrailing")]
        [DataRow("Multiple    Spaces", "MultipleSpaces")]
        [DataRow("Line1\r\nLine2", "Line1Line2")]
        [DataRow("Unicode Whitespace\u00A0Test", "UnicodeWhitespaceTest")]
        [DataRow("Café\u0301", "Café́")] // Normalization example
        [DataRow("Mixed \t \n \r Whitespace", "MixedWhitespace")]
        public void NormaliseWhitespace_ShouldRemoveAllWhitespace(string input, string expected)
        {
            // Act
            string result = StringHelper.NormaliseWhitespace(input);

            // Assert
            Assert.AreEqual(expected, result);
        }
    }
}