```mermaid
classDiagram
Year-->Month

class InfoSheet {
  -string _name
  -string _eMail
  -int _phoneNum
  -list _adress
  -list _furniturelist
  +int CalculCost(list furnitureList)
  +void SetName(string newName)
  +void Setters(var )//setter pour les variables

}
class Furniture{
    -string _name
    -float _cost

    +GetName()
    +GetCost()
}
class Calender{
    -int _yearList
    -list _monthList
    -void InitCalender()
}
class Year{
    int _year
}
class Month{
    -Date _dateList
}
class Date{
    -int _date
    -list _infoSheetList
}
```