// 所有界面文字都在这里。老界面的波兰语逐字抄过来；老界面没有的，自己写。
export const pl = {
  brand: 'Instant Delivery',
  navAbout: 'O nas',
  navPortal: 'Portal',
  footer: '© 2016 Marcin Chudy & Paweł Duszak',
  loading: 'Ładowanie…',

  // 校验
  required: 'To pole jest wymagane',
  notANumber: 'Wprowadź poprawną liczbę',
  badPackageId: 'Wprowadź poprawny numer paczki',
  weightRange: 'Paczka posiada niedopuszczalną wagę',
  lengthRange: 'Paczka posiada niedopuszczalną długość',
  widthRange: 'Paczka posiada niedopuszczalną szerokość',
  heightRange: 'Paczka posiada niedopuszczalną wysokość',

  // 通用的出错提示
  loadFailed: 'Nie udało się pobrać danych. Spróbuj ponownie później.',

  // 首页
  arrowPrev: '‹',
  arrowNext: '›',
  prevSlide: 'Poprzedni',
  nextSlide: 'Następny',
  slide1: 'Instant Delivery - dostarczymy twoje paczki do celu!',
  slide2Prefix: 'Poznaj naszą firmę - ',
  slide2Link: 'Kliknij tutaj',
  slide3: 'Dla nas każdy klient jest ważny',
  trackTitle: 'Śledź przesyłkę',
  trackText: 'Bądź na bieżąco. Sprawdź aktualny stan swojej przesyłki.',
  trackLabel: 'Numer przesyłki',
  trackPlaceholder: 'Numer przesyłki...',
  trackSubmit: 'Sprawdź',
  costTitle: 'Oblicz koszt przesyłki',
  costText: 'Przejdź do formularza umożliwiającego obliczenie kosztu przesyłki',
  costLink: 'Oblicz koszt przesyłki',
  accountTitle: 'Załóż konto',
  accountText: 'Konto klienta Instant Delivery umożliwia nadawanie paczek przez Internet.',
  portalLink: 'Przejdź do portalu',
  sellingPoints: [
    'Zapewniamy kompleksowe dostawy dla klientów indywidualnych',
    'Jesteśmy młodą rozwijającą się firmą',
    'Zadowolenie klienta jest naszym priorytetem',
    'Cenimy sobie szybkość działania',
    'Chętnie przyjmujemy uwagi od klientów na temat usług',
    'Zapraszamy do skorzystania z naszych usług!',
  ],

  // 关于我们
  aboutTitle: 'O nas',
  aboutText: 'Jesteśmy młodą firmą oferującą usługi kurierskie na terenie całej Polski.',

  // 算运费
  costPageTitle: 'Koszt nadania paczki',
  weightLabel: 'Waga [kg]',
  lengthLabel: 'Długość [cm]',
  widthLabel: 'Szerokość [cm]',
  heightLabel: 'Wysokość [cm]',
  calculate: 'Oblicz',
  costPrefix: 'Koszt paczki wynosi: ',
  currency: 'zł',
  costFailed: 'Nie udało się obliczyć kosztu. Spróbuj ponownie później.',

  // 查快递
  trackPageTitle: (id: string) => `Paczka numer ${id}`,
  colDate: 'Data i czas',
  colEvent: 'Zdarzenie',
  trackNotFound: 'Nie ma paczki o takim numerze. Sprawdź numer i spróbuj ponownie.',
  eventTypes: {
    ReadyToPickFromSender: 'Paczka czeka na odebranie od nadawcy',
    CourierAssignedToPickFrom: 'Przydzielono kuriera do odebrania paczki od klienta',
    RegisteredInWarehouse: 'Paczka zarejestrowana w magazynie',
    HandedToCourier: 'Paczka przekazana kurierowi',
    NoticeLeft: 'Pozostawione awizo',
    Delivered: 'Paczka dostarczona',
  } as Record<string, string>,

  // 门户外壳
  toggleMenu: 'Menu',
  navPackages: 'Moje przesyłki',
  navSend: 'Nadaj paczkę',
  navStatistics: 'Statystyki',
  navProfile: 'Mój profil',
  logout: 'Wyloguj',
  portalSoon: 'Ta strona jest w przygotowaniu.',

  // 表单通用
  saveFailed: 'Nie udało się zapisać. Spróbuj ponownie później.',
  passwordMin: 'Hasło musi składać się z co najmniej 6 znaków',
  passwordsDiffer: 'Hasła muszą się zgadzać',
  badEmail: 'Wprowadź poprawny adres email',
  firstName: 'Imię',
  lastName: 'Nazwisko',
  phoneNumber: 'Numer telefonu',
  street: 'Ulica',
  number: 'Numer domu',
  postalCode: 'Kod pocztowy',
  city: 'Miejscowość',
  state: 'Województwo',
  country: 'Kraj',

  // 登录
  username: 'Nazwa użytkownika',
  password: 'Hasło',
  login: 'Zaloguj',
  loginFailed: 'Nieprawidłowa nazwa użytkownika lub hasło',
  noAccount: 'Nie posiadasz jeszcze konta?',
  signupLink: 'Zarejestruj się',

  // 注册
  signupTitle: 'Dołącz do Instant Delivery',
  userName: 'Nazwa użytkownika',
  email: 'Email',
  confirmPassword: 'Potwierdź hasło',
  dateOfBirth: 'Data urodzenia',
  gender: 'Płeć',
  genderMale: 'Mężczyzna',
  genderFemale: 'Kobieta',
  signupSubmit: 'Zarejestruj się',
  accountCreatedTitle: 'Twoje konto zostało utworzone',
  accountCreatedText: 'Witamy wśród grona klientów Instant Delivery. Możesz od razu zalogować się za pomocą podanych nazwy użytkownika oraz hasła.',
  goToLogin: 'Przejdź do logowania',

  // 我的资料
  profileTitle: 'Mój profil',
  rank: 'Ranga',
  profileChange: 'Zmień dane',
  profileSave: 'Zmień dane',
  profileSaved: 'Dane zostały zmienione',
  profileFailed: 'Niepoprawne dane',

  // 修改密码
  passwordChange: 'Zmień hasło',
  currentPassword: 'Stare Hasło',
  newPassword: 'Nowe hasło',
  confirmNewPassword: 'Potwierdź nowe hasło',
  changePassword: 'Zmień hasło',
  passwordChanged: 'Hasło zostało zmienione',
  wrongPassword: 'Niepoprawne hasło',
  passwordFailed: 'Nie udało się zmienić hasła. Spróbuj ponownie później.',
};
