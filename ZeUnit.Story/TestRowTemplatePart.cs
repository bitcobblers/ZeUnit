namespace ZeUnit.Story;

public class TestRowTemplatePart : HandlebarsPart
{
    public TestRowTemplatePart()
    {
        this.Compile(new StringSource(
@"<div class='alert alert-{{status}}' role='alert'>   
    <h4>{{name}}</h4>
 </div>
<table class='table'>
{{#messages}}
    <tr>    
        <td>{{message}}</td>
    </tr>
{{/messages}}
</table>
"));
    }
}
