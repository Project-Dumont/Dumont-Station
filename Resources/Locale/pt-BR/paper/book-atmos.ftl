book-text-atmos-distro =
    A rede de distribuição, ou "distro" para os íntimos, é a linha da vida da estação. Ela é responsável por levar o ar da atmosférica para toda a estação.
    
    Os canos dela costumam ser pintados de Azul Discreto Vibrante, mas um jeito infalível de identificá-los é usar um scanner de piso para rastrear quais canos estão ligados às saídas de ar ativas da estação.
    
    A mistura de gás padrão da rede de distribuição é 20 graus Celsius, 78% nitrogênio e 22% oxigênio. Você pode conferir isso usando um analisador de gás num cano da distro ou em qualquer saída de ar ligada a ela. Circunstâncias especiais podem exigir misturas especiais.
    
    Na hora de decidir a pressão da distro, há algumas coisas a considerar. As saídas de ar ativas regulam a pressão da estação, então, desde que tudo esteja funcionando direito, não existe pressão de distro alta demais.
    
    Uma pressão de distro mais alta permite que a rede funcione como um reservatório entre os mineradores de gás e as saídas de ar, oferecendo uma quantidade significativa de ar extra que pode ser usada para repressurizar a estação depois de uma despressurização.
    
    Uma pressão de distro mais baixa reduz a quantidade de gás perdido caso a distro seja exposta ao espaço, um jeito rápido de lidar com contaminação da distro. Ela também pode ajudar a retardar ou evitar a sobrepressurização da estação em caso de problemas nas saídas de ar.
    
    As pressões de distro mais comuns ficam na faixa de 300-375 kPa, mas outras pressões podem ser usadas por quem conhece os riscos e benefícios.
    
    A pressão da rede é determinada pela última bomba que bombeia para ela. Para evitar gargalos, todas as outras bombas entre os mineradores e a última bomba devem estar na vazão máxima, e qualquer dispositivo desnecessário deve ser removido.
    
    Você pode validar a pressão da distro com um analisador de gás, mas lembre-se de que uma demanda alta, causada por coisas como despressurizações, pode deixar a distro abaixo da pressão-alvo por longos períodos. Então, se você vir uma queda de pressão, não entre em pânico: ela pode ser temporária.

book-text-atmos-waste =
    A rede de resíduos é o principal sistema responsável por manter o ar da estação livre de contaminantes.
    
    Você pode identificar os canos dela pela agradável cor Vermelho Fosco ou usando um scanner de piso para rastrear quais canos estão ligados aos purificadores da estação.
    
    A rede de resíduos é usada para transportar os gases residuais, para serem filtrados ou jogados no espaço. O ideal é manter a pressão em 0 kPa, mas às vezes ela pode ficar numa pressão baixa, acima de zero, durante o uso.
    
    Os técnicos podem escolher entre filtrar os gases residuais ou jogá-los no espaço. Jogar no espaço é mais rápido, mas filtrar permite que os gases sejam reaproveitados para reciclagem ou venda.
    
    A rede de resíduos também pode ser usada para diagnosticar problemas atmosféricos na estação. Níveis altos de um gás residual podem indicar um grande vazamento, enquanto a presença de gases que não são resíduos pode indicar um problema na configuração ou na conexão física de um purificador. Se os gases estiverem em alta temperatura, pode ser sinal de incêndio.

book-text-atmos-alarms =
    Os alarmes de ar ficam espalhados pelas estações para permitir o gerenciamento e o monitoramento da atmosfera local.
    
    A interface do alarme de ar mostra aos técnicos uma lista dos sensores conectados, suas leituras e permite ajustar os limites. Esses limites determinam o estado de alarme do alarme de ar. Os técnicos também podem usar a interface para definir a pressão-alvo das saídas de ar e configurar a velocidade de operação e os gases-alvo dos purificadores.
    
    Embora a interface permita o ajuste fino dos dispositivos sob o controle do alarme de ar, também há vários modos disponíveis para configurar o alarme rapidamente. Esses modos são ativados automaticamente quando o estado do alarme muda:
    - Filtragem: o modo padrão
    - Filtragem (ampla): um modo de filtragem que muda o funcionamento dos purificadores para cobrir uma área maior
    - Encher: desativa os purificadores e coloca as saídas de ar na pressão máxima
    - Pânico: desativa as saídas de ar e coloca os purificadores em modo de sucção
    
    Uma multiferramenta ou um configurador de rede pode ser usado para ligar dispositivos aos alarmes de ar.

book-text-atmos-vents =
    Abaixo está um guia rápido de referência para vários dispositivos atmosféricos:
    
    Saídas de ar passivas:
    Estas saídas não precisam de energia. Elas deixam os gases fluírem livremente para dentro e para fora da rede de canos a que estão ligadas.
    
    Saídas de ar ativas:
    Estas são as saídas mais comuns na estação. Elas têm uma bomba interna e precisam de energia. Por padrão, só bombeiam gases para fora dos canos, e só até 101 kPa. No entanto, podem ser reconfiguradas com um alarme de ar. Elas também travam se a sala estiver abaixo de 1 kPa, para evitar bombear gases para o espaço.
    
    Purificadores de ar:
    Estes dispositivos permitem remover gases do ambiente e colocá-los na rede de canos conectada. Podem ser configurados para selecionar gases específicos quando conectados a um alarme de ar.
    
    Injetores de ar:
    Os injetores são parecidos com as saídas de ar ativas, mas não têm bomba interna e não precisam de energia. Não podem ser configurados, mas conseguem continuar bombeando gases até pressões muito mais altas.
