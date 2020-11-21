# Usage

var prtg = new[]
{
	new Result("first channel", 123.45, option1:"value", option2: "value"),                
	new Result("second channel", 12)
};

Console.WriteLine(prtg.ToXml());

# Available Options
* ValueLookupName
* Unit
* CustomUnit
* LimitMinWarning
* LimitMinError
* LimitMaxWarning
* LimitMaxError
* DecimalMode
* LimitMode