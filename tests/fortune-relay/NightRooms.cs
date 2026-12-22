using FestivalRelay;
using Sillyeok;

internal static class NightRooms
{
    static void Check(bool valid,string why)
    {
        if(!valid) throw new Exception("night room: "+why);
    }

    static void CheckVersions()
    {
        foreach(bool modernHost in new[]{false,true}) {
            var rooms=new Rooms(()=>841737u);
            Request Hello(bool modern,string code=null) => new Request {
                Op=code==null?"create":"join",Code=code,SupportsTurns=true,SupportsBlack=modern,
                Protocol=Wire.Protocol,SupportsPayback=true,SupportsLobby=true
            };
            var host=rooms.Enter(Hello(modernHost));
            var guest=rooms.Enter(Hello(!modernHost,host.player.Code));
            Check(guest.error==null,"0.18 quick admission");
            rooms.Receive(host.player,host.id,new Request {Op="level",Value=5});
            rooms.Receive(host.player,host.id,new Request {Op="ready",Value=1});
            rooms.Receive(guest.player,guest.id,new Request {Op="ready",Value=1});
            var view=Wire.Decode<Report>(rooms.Snapshot(guest.player,guest.id));
            Check(view.IsValid() && view.Playing && !view.NewRules && view.Level==0 &&
                view.State.Turn!=null && !view.State.Turn.Expanded,"0.18 quick host compatibility");
        }
        foreach(bool hostGold in new[]{true,false})
        foreach(bool guestGold in new[]{true,false})
        foreach(bool expedition in new[]{true,false}) {
            var rooms=new Rooms(()=>9879121u);
            Request HelloGold(bool gold,string code=null) => new Request {
                Op=code==null?"create":"join",Code=code,SupportsTurns=true,SupportsBlack=true,SupportsGold=gold,SupportsStunts=gold && code==null,
                Expedition=code==null && expedition,Protocol=Wire.Protocol,SupportsPayback=true,SupportsLobby=true
            };
            var host=rooms.Enter(HelloGold(hostGold));
            var guest=rooms.Enter(HelloGold(guestGold,host.player.Code));
            var before=Wire.Decode<Report>(rooms.Snapshot(host.player,host.id));
            Check(before.IsValid() && before.NewRules && !before.StuntRules && before.GoldRules==(hostGold && guestGold),"gilded lobby");
            rooms.Receive(host.player,host.id,new Request {Op="ready",Value=1});
            rooms.Receive(guest.player,guest.id,new Request {Op="ready",Value=1});
            var view=Wire.Decode<Report>(rooms.Snapshot(guest.player,guest.id));
            Check(view.IsValid() && view.Playing && !view.StuntRules && view.State.Night?.Stunts!=true && view.State.Turn.Expanded &&
                view.State.Turn.Gold==(hostGold && guestGold) && view.GoldRules==view.State.Turn.Gold,"0.19 rules");
            view.GoldRules=!view.GoldRules;
            Check(!view.IsValid(),"mismatched gilded rules");
            if(hostGold && guestGold) {
                var stale=HelloGold(false,guest.player.Code); stale.Op="resume"; stale.Ticket=view.Ticket;
                Check(rooms.Enter(stale).error!=null,"no downgrade in gold match");
            }
        }
        foreach(bool currentHost in new[]{true,false}) {
            var rooms=new Rooms(()=>36454u);
            Request Gear(bool mix,string code=null) => new Request {
                Op=code==null?"create":"join",Code=code,SupportsTurns=true,SupportsBlack=true,SupportsGold=true,
                SupportsStunts=true,SupportsMix=mix,Expedition=code==null,Protocol=Wire.Protocol,SupportsLobby=true
            };
            var impossible=Gear(true);
            impossible.SupportsStunts=false;
            Check(rooms.Enter(impossible).error!=null,"mix without stunts");
            var host=rooms.Enter(Gear(currentHost));
            var guest=rooms.Enter(Gear(!currentHost,host.player.Code));
            rooms.Receive(host.player,host.id,new Request{Op="ready",Value=1});
            rooms.Receive(guest.player,guest.id,new Request{Op="ready",Value=1});
            var report=Wire.Decode<Report>(rooms.Snapshot(host.player,host.id));
            Check(report.IsValid() && report.StuntRules && !report.MixRules && !report.State.Night.MixedGear,"0.21 fallback");
            report.MixRules=true;
            Check(!report.IsValid(),"mismatched gear mode advertised");
        }
        foreach(bool first in new[]{true,false}) {
            var rooms=new Rooms(()=>65535978u);
            Request Hello(bool signals,string code=null) => new Request {
                Op=code==null?"create":"join",Code=code,Protocol=Wire.Protocol,Expedition=code==null,
                SupportsLobby=true,SupportsTurns=true,SupportsBlack=true,SupportsGold=true,
                SupportsStunts=true,SupportsMix=true,SupportsSignals=signals
            };
            var invalid=Hello(false);
            invalid.SupportsCarry=true;
            Check(rooms.Enter(invalid).error!=null,"shipment without signals");
            var send=Hello(true);
            send.SupportsCarry=first;
            var box=rooms.Enter(send);
            var accept=Hello(true,box.player.Code);
            accept.SupportsCarry=!first;
            var other=rooms.Enter(accept);
            rooms.Receive(box.player,box.id,new Request{Op="ready",Value=1});
            rooms.Receive(other.player,other.id,new Request{Op="ready",Value=1});
            var shared=Wire.Decode<Report>(rooms.Snapshot(other.player,other.id));
            Check(shared.IsValid() && shared.Playing && shared.SignalRules && !shared.CarryRules &&
                !shared.State.Night.Carries,"0.23 fallback with broadcasts");
            shared.CarryRules=true;
            Check(!shared.IsValid(),"mismatched shipment room");
            Request New(bool aware,string code=null)
            {
                var p=Hello(true,code);
                p.SupportsClauses=aware;
                p.SupportsTraffic=p.SupportsCarry=true;
                return p;
            }
            var fakeRibbon=New(true); fakeRibbon.SupportsRibbons=true;
            Check(rooms.Enter(fakeRibbon).error!=null,"ribbon without costumes");
            Request Parcel(bool canTie,string code=null) {
                var p=New(true,code);
                p.SupportsDetours=p.SupportsHabits=p.SupportsBands=p.SupportsTape=p.SupportsVisitors=true;
                p.SupportsRecipes=p.SupportsMasks=true;
                p.SupportsRibbons=canTie;
                return p;
            }
            Request Cast(bool transfer,bool tandem,string code=null) {
                var p=Parcel(true,code);
                p.SupportsBooths=true; p.SupportsTransfers=transfer; p.SupportsTandems=tandem;
                return p;
            }
            Check(rooms.Enter(Cast(false,true)).error!=null,"tandem without transfers");
            Request Sale(bool aware,string code=null) {
                var p=Cast(true,true,code);
                p.SupportsBonuses=aware;
                return p;
            }
            Request March(bool aware,string code=null) {
                var p=Sale(true,code);
                p.SupportsParades=aware;
                return p;
            }
            Request Rescue(bool aware,string code=null) {
                var p=March(true,code);
                p.SupportsRescues=aware;
                return p;
            }
            Request Drink(bool aware,string code=null) {
                var p=Rescue(true,code);
                p.SupportsDrinks=aware;
                return p;
            }
            Request Charm(bool aware,string code=null) {
                var p=Drink(true,code);
                p.SupportsCharms=aware;
                return p;
            }
            Request Dodge(bool aware,string code=null) {
                var p=Charm(true,code);
                p.SupportsDodges=aware;
                return p;
            }
            Request Kick(bool aware,string code=null) {
                var p=Dodge(true,code);
                p.SupportsKicks=aware;
                return p;
            }
            Request Tune(bool aware,string code=null) {
                var p=Kick(true,code);
                p.SupportsTunes=aware;
                return p;
            }
            Request Scratch(bool aware,string code=null) {
                var p=Tune(true,code);
                p.SupportsScratches=aware;
                return p;
            }
            var badSlip=Scratch(true); badSlip.SupportsTunes=false;
            Check(rooms.Enter(badSlip).error!=null,"lottery requires repairs");
            var slipBuyer=rooms.Enter(Scratch(first));
            var cashier=rooms.Enter(Scratch(!first,slipBuyer.player.Code));
            rooms.Receive(slipBuyer.player,slipBuyer.id,new Request {Op="ready",Value=1});
            rooms.Receive(cashier.player,cashier.id,new Request {Op="ready",Value=1});
            var noSlip=Wire.Decode<Report>(rooms.Snapshot(cashier.player,cashier.id));
            Check(noSlip.IsValid() && noSlip.Playing && noSlip.TuneRules && !noSlip.ScratchRules &&
                !noSlip.State.Night.Scratches && !noSlip.State.Night.SpreadRewards && noSlip.State.Night.ScratchLog.Length==0,
                "0.59 keeps repairs in either seat");
            noSlip.ScratchRules=true;
            Check(!noSlip.IsValid(),"lottery rules mismatch");
            var fakeTune=Tune(true); fakeTune.SupportsKicks=false;
            Check(rooms.Enter(fakeTune).error!=null,"repair without shoes");
            var mechanic=rooms.Enter(Tune(first));
            var tuner=rooms.Enter(Tune(!first,mechanic.player.Code));
            rooms.Receive(mechanic.player,mechanic.id,new Request {Op="ready",Value=1});
            rooms.Receive(tuner.player,tuner.id,new Request {Op="ready",Value=1});
            var noTune=Wire.Decode<Report>(rooms.Snapshot(tuner.player,tuner.id));
            Check(noTune.IsValid() && noTune.Playing && noTune.KickRules && !noTune.TuneRules &&
                !noTune.State.Night.Tunes && noTune.State.Night.TuneLog.Length==0,
                "0.57 keeps shoes in either seat");
            noTune.TuneRules=true;
            Check(!noTune.IsValid(),"tune rules mismatch");
            var fakeKick=Kick(true); fakeKick.SupportsDodges=false;
            Check(rooms.Enter(fakeKick).error!=null,"kick without dodgeball");
            var shooter=rooms.Enter(Kick(first));
            var walker=rooms.Enter(Kick(!first,shooter.player.Code));
            rooms.Receive(shooter.player,shooter.id,new Request {Op="ready",Value=1});
            rooms.Receive(walker.player,walker.id,new Request {Op="ready",Value=1});
            var previous=Wire.Decode<Report>(rooms.Snapshot(walker.player,walker.id));
            Check(previous.IsValid() && previous.Playing && previous.DodgeRules && !previous.KickRules &&
                !previous.State.Night.Kicks && previous.State.Night.KickLog.Length==0,
                "0.56 keeps dodgeball in either seat");
            previous.KickRules=true;
            Check(!previous.IsValid(),"kick rules mismatch");
            var fakeDodge=Dodge(true); fakeDodge.SupportsCharms=false;
            Check(rooms.Enter(fakeDodge).error!=null,"dodge without keyrings");
            var pitcher=rooms.Enter(Dodge(first));
            var catcher=rooms.Enter(Dodge(!first,pitcher.player.Code));
            rooms.Receive(pitcher.player,pitcher.id,new Request {Op="ready",Value=1});
            rooms.Receive(catcher.player,catcher.id,new Request {Op="ready",Value=1});
            var oldGame=Wire.Decode<Report>(rooms.Snapshot(catcher.player,catcher.id));
            Check(oldGame.IsValid() && oldGame.Playing && oldGame.CharmRules && !oldGame.DodgeRules &&
                !oldGame.State.Night.Dodges && oldGame.State.Night.DodgeLog.Length==0,
                "0.54 keeps keyrings in either seat");
            oldGame.DodgeRules=true;
            Check(!oldGame.IsValid(),"dodge rules mismatch");
            var fakeCharm=Charm(true); fakeCharm.SupportsDrinks=false;
            Check(rooms.Enter(fakeCharm).error!=null,"charms without drinks");
            var seller=rooms.Enter(Charm(first));
            var buyer=rooms.Enter(Charm(!first,seller.player.Code));
            rooms.Receive(seller.player,seller.id,new Request {Op="ready",Value=1});
            rooms.Receive(buyer.player,buyer.id,new Request {Op="ready",Value=1});
            var prior=Wire.Decode<Report>(rooms.Snapshot(buyer.player,buyer.id));
            Check(prior.IsValid() && prior.Playing && prior.DrinkRules && !prior.CharmRules &&
                !prior.State.Night.Charms && prior.State.Night.CharmLog.Length==0,
                "0.53 keeps refills in either seat");
            prior.CharmRules=true;
            Check(!prior.IsValid(),"charms mismatch");
            var fakeCup=Drink(true); fakeCup.SupportsRescues=false;
            Check(rooms.Enter(fakeCup).error!=null,"drinks without rescues");
            var barista=rooms.Enter(Drink(first));
            var customer=rooms.Enter(Drink(!first,barista.player.Code));
            rooms.Receive(barista.player,barista.id,new Request {Op="ready",Value=1});
            rooms.Receive(customer.player,customer.id,new Request {Op="ready",Value=1});
            var oldCup=Wire.Decode<Report>(rooms.Snapshot(customer.player,customer.id));
            Check(oldCup.IsValid() && oldCup.Playing && oldCup.RescueRules && !oldCup.DrinkRules &&
                !oldCup.State.Night.Drinks && oldCup.State.Night.FizzLog.Length==0,
                "0.52 keeps rescues in either seat");
            oldCup.DrinkRules=true;
            Check(!oldCup.IsValid(),"drinks mismatch");
            var fakeRescue=Rescue(true); fakeRescue.SupportsParades=false;
            Check(rooms.Enter(fakeRescue).error!=null,"rescue without parade rules");
            var helper=rooms.Enter(Rescue(first));
            var friend=rooms.Enter(Rescue(!first,helper.player.Code));
            rooms.Receive(helper.player,helper.id,new Request {Op="ready",Value=1});
            rooms.Receive(friend.player,friend.id,new Request {Op="ready",Value=1});
            var oldRescue=Wire.Decode<Report>(rooms.Snapshot(friend.player,friend.id));
            Check(oldRescue.IsValid() && oldRescue.Playing && oldRescue.ParadeRules && !oldRescue.RescueRules &&
                !oldRescue.State.Night.Rescues && oldRescue.State.Night.RescueLog.Length==0,
                "0.50 keeps parades in either seat");
            oldRescue.RescueRules=true;
            Check(!oldRescue.IsValid(),"rescue mismatch");
            var fakeParade=March(true); fakeParade.SupportsBonuses=false;
            Check(rooms.Enter(fakeParade).error!=null,"parades without bonus rules");
            var band=rooms.Enter(March(first));
            var fan=rooms.Enter(March(!first,band.player.Code));
            rooms.Receive(band.player,band.id,new Request {Op="ready",Value=1});
            rooms.Receive(fan.player,fan.id,new Request {Op="ready",Value=1});
            var oldParade=Wire.Decode<Report>(rooms.Snapshot(fan.player,fan.id));
            Check(oldParade.IsValid() && oldParade.Playing && oldParade.BonusRules && !oldParade.ParadeRules &&
                !oldParade.State.Night.Parades && oldParade.State.Night.Floats==0,"0.49 keeps bonuses in either seat");
            oldParade.ParadeRules=true;
            Check(!oldParade.IsValid(),"parade mismatch");
            var fakeSale=Sale(true); fakeSale.SupportsTandems=false;
            Check(rooms.Enter(fakeSale).error!=null,"bonus without tandem");
            var clerk=rooms.Enter(Sale(first));
            var regular=rooms.Enter(Sale(!first,clerk.player.Code));
            rooms.Receive(clerk.player,clerk.id,new Request {Op="ready",Value=1});
            rooms.Receive(regular.player,regular.id,new Request {Op="ready",Value=1});
            var oldBill=Wire.Decode<Report>(rooms.Snapshot(regular.player,regular.id));
            Check(oldBill.IsValid() && oldBill.Playing && oldBill.TandemRules && !oldBill.BonusRules &&
                !oldBill.State.Night.Bonuses,"0.48 keeps tandems in either seat");
            oldBill.BonusRules=true;
            Check(!oldBill.IsValid(),"bonus mismatch");
            var director=rooms.Enter(Cast(true,first));
            var duetGuest=rooms.Enter(Cast(true,!first,director.player.Code));
            rooms.Receive(director.player,director.id,new Request {Op="ready",Value=1});
            rooms.Receive(duetGuest.player,duetGuest.id,new Request {Op="ready",Value=1});
            var oldShow=Wire.Decode<Report>(rooms.Snapshot(duetGuest.player,duetGuest.id));
            Check(oldShow.IsValid() && oldShow.Playing && oldShow.TransferRules && !oldShow.TandemRules &&
                !oldShow.State.Night.Tandems,"0.46 keeps transfers in either seat");
            oldShow.TandemRules=true;
            Check(!oldShow.IsValid(),"tandem mismatch");
            var fakeTransfer=Parcel(true);
            fakeTransfer.SupportsTransfers=true;
            Check(rooms.Enter(fakeTransfer).error!=null,"transfer without booths");
            var driver=Parcel(true);
            driver.SupportsBooths=true;
            driver.SupportsTransfers=first;
            var bus=rooms.Enter(driver);
            var passenger=Parcel(true,bus.player.Code);
            passenger.SupportsBooths=true;
            passenger.SupportsTransfers=!first;
            var rider=rooms.Enter(passenger);
            rooms.Receive(bus.player,bus.id,new Request {Op="ready",Value=1});
            rooms.Receive(rider.player,rider.id,new Request {Op="ready",Value=1});
            var oldBus=Wire.Decode<Report>(rooms.Snapshot(bus.player,bus.id));
            Check(oldBus.IsValid() && oldBus.Playing && oldBus.BoothRules && !oldBus.TransferRules &&
                !oldBus.State.Night.Transfers,"0.43 keeps booths and skips transfers in either seat");
            oldBus.TransferRules=true;
            Check(!oldBus.IsValid(),"transfer mismatch");

            var fakeBooth=Parcel(false);
            fakeBooth.SupportsBooths=true;
            Check(rooms.Enter(fakeBooth).error!=null,"booth without ribbon rules");
            var boothHost=Parcel(true);
            boothHost.SupportsBooths=first;
            var spinner=rooms.Enter(boothHost);
            var boothGuest=Parcel(true,spinner.player.Code);
            boothGuest.SupportsBooths=!first;
            var token=rooms.Enter(boothGuest);
            rooms.Receive(spinner.player,spinner.id,new Request {Op="ready",Value=1});
            rooms.Receive(token.player,token.id,new Request {Op="ready",Value=1});
            var oldPark=Wire.Decode<Report>(rooms.Snapshot(spinner.player,spinner.id));
            Check(oldPark.IsValid() && oldPark.Playing && oldPark.RibbonRules && !oldPark.BoothRules &&
                !oldPark.State.Night.Booths,"0.41 plays normal second streets and retains ribbons in either seat");
            oldPark.BoothRules=true;
            Check(!oldPark.IsValid(),"booth mismatch");
            var guestList=rooms.Enter(Parcel(first));
            var lastSeat=rooms.Enter(Parcel(!first,guestList.player.Code));
            rooms.Receive(guestList.player,guestList.id,new Request {Op="ready",Value=1});
            rooms.Receive(lastSeat.player,lastSeat.id,new Request {Op="ready",Value=1});
            var unwrapped=Wire.Decode<Report>(rooms.Snapshot(guestList.player,guestList.id));
            Check(unwrapped.IsValid() && unwrapped.Playing && unwrapped.MaskRules && !unwrapped.RibbonRules &&
                !unwrapped.State.Night.Ribbons,"0.39 preserves costumes without ribbons in either seat");
            unwrapped.RibbonRules=true;
            Check(!unwrapped.IsValid(),"ribbon mismatch");
            var fakeMask=New(true); fakeMask.SupportsMasks=true;
            Check(rooms.Enter(fakeMask).error!=null,"mask without recipes");
            var lead=New(true);
            lead.SupportsDetours=lead.SupportsHabits=lead.SupportsBands=lead.SupportsTape=lead.SupportsVisitors=lead.SupportsRecipes=true;
            lead.SupportsMasks=first;
            var cast=rooms.Enter(lead);
            var understudy=New(true,cast.player.Code);
            understudy.SupportsDetours=understudy.SupportsHabits=understudy.SupportsBands=understudy.SupportsTape=understudy.SupportsVisitors=understudy.SupportsRecipes=true;
            understudy.SupportsMasks=!first;
            var actor=rooms.Enter(understudy);
            rooms.Receive(cast.player,cast.id,new Request {Op="ready",Value=1});
            rooms.Receive(actor.player,actor.id,new Request {Op="ready",Value=1});
            var film=Wire.Decode<Report>(rooms.Snapshot(cast.player,cast.id));
            Check(film.IsValid() && film.Playing && film.RecipeRules && !film.MaskRules &&
                !film.State.Night.Masks,"0.38 in either seat retains recipes without costumes");
            film.MaskRules=true;
            Check(!film.IsValid(),"mask mismatch");
            var fakeRecipe=New(true); fakeRecipe.SupportsRecipes=true;
            Check(rooms.Enter(fakeRecipe).error!=null,"menu without detour support");
            var chef=New(true);
            chef.SupportsDetours=chef.SupportsHabits=chef.SupportsBands=chef.SupportsTape=chef.SupportsVisitors=true;
            chef.SupportsRecipes=first;
            var kitchen=rooms.Enter(chef);
            var cook=New(true,kitchen.player.Code);
            cook.SupportsDetours=cook.SupportsHabits=cook.SupportsBands=cook.SupportsTape=cook.SupportsVisitors=true;
            cook.SupportsRecipes=!first;
            var baker=rooms.Enter(cook);
            rooms.Receive(kitchen.player,kitchen.id,new Request {Op="ready",Value=1});
            rooms.Receive(baker.player,baker.id,new Request {Op="ready",Value=1});
            var order=Wire.Decode<Report>(rooms.Snapshot(kitchen.player,kitchen.id));
            Check(order.IsValid() && order.Playing && order.DetourRules && !order.RecipeRules &&
                !order.State.Night.Recipes,"0.34 in either seat retains detours without recipes");
            order.RecipeRules=true;
            Check(!order.IsValid(),"secret menu mismatch");
            var fakeSign=New(true); fakeSign.SupportsDetours=true;
            Check(rooms.Enter(fakeSign).error!=null,"side street without habit support");
            var pilot=New(true);
            pilot.SupportsHabits=pilot.SupportsBands=pilot.SupportsTape=pilot.SupportsVisitors=true;
            pilot.SupportsDetours=first;
            var cockpit=rooms.Enter(pilot);
            var copilot=New(true,cockpit.player.Code);
            copilot.SupportsHabits=copilot.SupportsBands=copilot.SupportsTape=copilot.SupportsVisitors=true;
            copilot.SupportsDetours=!first;
            var backseat=rooms.Enter(copilot);
            rooms.Receive(cockpit.player,cockpit.id,new Request {Op="ready",Value=1});
            rooms.Receive(backseat.player,backseat.id,new Request {Op="ready",Value=1});
            var boarded=Wire.Decode<Report>(rooms.Snapshot(cockpit.player,cockpit.id));
            Check(boarded.IsValid() && boarded.Playing && boarded.HabitRules && !boarded.DetourRules &&
                !boarded.State.Night.Detours,"0.32 in either seat retains jobs without detours");
            boarded.DetourRules=true;
            Check(!boarded.IsValid(),"detour mismatch");
            var fakeHabit=New(true); fakeHabit.SupportsHabits=true;
            Check(rooms.Enter(fakeHabit).error!=null,"habit without visitors");
            var worker=New(true);
            worker.SupportsBands=worker.SupportsTape=worker.SupportsVisitors=true;
            worker.SupportsHabits=first;
            var desk=rooms.Enter(worker);
            var mate=New(true,desk.player.Code);
            mate.SupportsBands=mate.SupportsTape=mate.SupportsVisitors=true;
            mate.SupportsHabits=!first;
            var partner=rooms.Enter(mate);
            rooms.Receive(desk.player,desk.id,new Request {Op="ready",Value=1});
            rooms.Receive(partner.player,partner.id,new Request {Op="ready",Value=1});
            var notice=Wire.Decode<Report>(rooms.Snapshot(desk.player,desk.id));
            Check(notice.IsValid() && notice.Playing && notice.VisitorRules && !notice.HabitRules &&
                !notice.State.Night.Habits,"0.29 in either seat retains guests but no habits");
            notice.HabitRules=true;
            Check(!notice.IsValid(),"mismatched habit agreement");
            var fakeVisitor=New(true); fakeVisitor.SupportsVisitors=true; fakeVisitor.SupportsBands=true;
            Check(rooms.Enter(fakeVisitor).error!=null,"visitor without tape");
            var pass=New(true);
            pass.SupportsBands=pass.SupportsTape=true;
            pass.SupportsVisitors=first;
            var visitorSeat=rooms.Enter(pass);
            var neighbor=New(true,visitorSeat.player.Code);
            neighbor.SupportsBands=neighbor.SupportsTape=true;
            neighbor.SupportsVisitors=!first;
            var visitorFriend=rooms.Enter(neighbor);
            rooms.Receive(visitorSeat.player,visitorSeat.id,new Request {Op="ready",Value=1});
            rooms.Receive(visitorFriend.player,visitorFriend.id,new Request {Op="ready",Value=1});
            var visitorView=Wire.Decode<Report>(rooms.Snapshot(visitorSeat.player,visitorSeat.id));
            Check(visitorView.IsValid() && visitorView.Playing && visitorView.TapeRules && !visitorView.VisitorRules &&
                !visitorView.State.Night.Visitors,"0.28 in either seat retains the original 191 to 196 tickets");
            visitorView.VisitorRules=true;
            Check(!visitorView.IsValid(),"mismatched visitor agreement");
            var unsupportedTape=New(true); unsupportedTape.SupportsTape=true;
            Check(rooms.Enter(unsupportedTape).error!=null,"tape without bands");
            var tapedHost=New(true); tapedHost.SupportsBands=true; tapedHost.SupportsTape=first;
            var tapeSeat=rooms.Enter(tapedHost);
            var tapedGuest=New(true,tapeSeat.player.Code); tapedGuest.SupportsBands=true; tapedGuest.SupportsTape=!first;
            var tapeFriend=rooms.Enter(tapedGuest);
            rooms.Receive(tapeSeat.player,tapeSeat.id,new Request {Op="ready",Value=1});
            rooms.Receive(tapeFriend.player,tapeFriend.id,new Request {Op="ready",Value=1});
            var tapeView=Wire.Decode<Report>(rooms.Snapshot(tapeSeat.player,tapeSeat.id));
            Check(tapeView.IsValid() && tapeView.Playing && tapeView.BandRules && !tapeView.TapeRules &&
                !tapeView.State.Night.Taped,"0.27 in either seat keeps bands and no tape");
            tapeView.TapeRules=true;
            Check(!tapeView.IsValid(),"mismatched tape agreement");
            var unsupportedBand=New(false); unsupportedBand.SupportsBands=true;
            Check(rooms.Enter(unsupportedBand).error!=null,"bands without clauses");
            var foreman=New(true); foreman.SupportsBands=first; foreman.Level=NightBand.Inferno;
            var bossSeat=rooms.Enter(foreman);
            var recruit=New(true,bossSeat.player.Code); recruit.SupportsBands=!first;
            var second=rooms.Enter(recruit);
            var approved=new Request {Op="ready",Value=1,Screen=NightBand.Inferno};
            rooms.Receive(bossSeat.player,bossSeat.id,approved);
            rooms.Receive(second.player,second.id,approved);
            var compatibility=Wire.Decode<Report>(rooms.Snapshot(second.player,second.id));
            Check(compatibility.IsValid() && compatibility.Playing && !compatibility.BandRules &&
                compatibility.ClauseRules && !compatibility.State.Night.Armbands &&
                compatibility.State.Night.Bands.Length==0 && compatibility.Level==NightBand.Inferno,
                "0.26 in either seat keeps clauses at hell difficulty");
            compatibility.BandRules=true;
            Check(!compatibility.IsValid(),"mixed band rule");
            var invalidInsert=New(true);
            invalidInsert.SupportsTraffic=false;
            Check(rooms.Enter(invalidInsert).error!=null,"insert without vehicles");
            var impossible=New(false);
            impossible.Waiver=true;
            Check(rooms.Enter(impossible).error!=null,"old client requests waiver");
            var both=New(true);
            both.Party=both.Waiver=true;
            Check(rooms.Enter(both).error!=null,"two special openings");
            var trial=New(true);
            trial.Waiver=true;
            var manager=rooms.Enter(trial);
            Check(manager.error==null && rooms.Enter(New(false,manager.player.Code)).error!=null,"reject old waiver visitor");
            var hearing=rooms.Enter(New(first));
            var visitor=rooms.Enter(New(!first,hearing.player.Code));
            rooms.Receive(hearing.player,hearing.id,new Request {Op="waiver",Value=1});
            rooms.Receive(hearing.player,hearing.id,new Request {Op="ready",Value=1});
            rooms.Receive(visitor.player,visitor.id,new Request {Op="ready",Value=1});
            var older=Wire.Decode<Report>(rooms.Snapshot(visitor.player,visitor.id));
            Check(older.IsValid() && older.Playing && older.TrafficRules && older.State.Night.Traffic &&
                !older.ClauseRules && !older.State.Night.Clauses && !older.Waiver,"0.25 in either seat");
            older.ClauseRules=true;
            Check(!older.IsValid(),"mismatched clause room");
            var noCarry=Hello(true);
            noCarry.SupportsTraffic=true;
            Check(rooms.Enter(noCarry).error!=null,"road without carry");
            var up=Hello(true); up.SupportsCarry=true; up.SupportsTraffic=first;
            var firstSeat=rooms.Enter(up);
            var down=Hello(true,firstSeat.player.Code); down.SupportsCarry=true; down.SupportsTraffic=!first;
            var secondSeat=rooms.Enter(down);
            rooms.Receive(firstSeat.player,firstSeat.id,new Request{Op="ready",Value=1});
            rooms.Receive(secondSeat.player,secondSeat.id,new Request{Op="ready",Value=1});
            var oldCarry=Wire.Decode<Report>(rooms.Snapshot(firstSeat.player,firstSeat.id));
            Check(oldCarry.IsValid() && oldCarry.Playing && oldCarry.CarryRules && oldCarry.State.Night.Carries &&
                !oldCarry.TrafficRules && !oldCarry.State.Night.Traffic,"0.24 retains parcels without roads");
            oldCarry.TrafficRules=true;
            Check(!oldCarry.IsValid(),"mismatched road room");
            var special=Hello(true);
            special.Party=true; special.Expedition=false;
            Check(rooms.Enter(special).error!=null,"no quick special");
            special.Expedition=true; special.SupportsMix=false;
            Check(rooms.Enter(special).error!=null,"no obsolete special");
            var host=rooms.Enter(Hello(first));
            var guest=rooms.Enter(Hello(!first,host.player.Code));
            rooms.Receive(host.player,host.id,new Request{Op="party",Value=1});
            rooms.Receive(host.player,host.id,new Request{Op="ready",Value=1});
            rooms.Receive(guest.player,guest.id,new Request{Op="ready",Value=1});
            var report=Wire.Decode<Report>(rooms.Snapshot(guest.player,guest.id));
            Check(report.IsValid() && report.Playing && report.MixRules && !report.SignalRules &&
                !report.Party && !report.State.Night.Signals,"0.22 expedition fallback");
            report.SignalRules=true;
            Check(!report.IsValid(),"mismatched broadcast mode");
            special.SupportsMix=true;
            var group=rooms.Enter(special);
            Check(group.error==null && rooms.Enter(Hello(false,group.player.Code)).error!=null,"host-only show");
        }
        Check(new Request { Op="waiver",Value=1 }.GuestCommand()==null,"guest cannot sign for everyone");
        Check(new Request { Op="party",Value=1 }.GuestCommand()==null,"guest cannot choose special");
        var r=new Rooms(()=>12345u);
        var create=new Request{Op="create",Protocol=Wire.Protocol,SupportsBlack=true,SupportsTurns=true,Level=5};
        var a=r.Enter(create);
        var b=r.Enter(new Request{Op="join",Protocol=Wire.Protocol,SupportsBlack=true,SupportsTurns=true,Code=a.player.Code});
        Check(a.error==null && b.error==null,"difficulty at creation");
        r.Receive(a.player,a.id,new Request {Op="ready",Value=1,Screen=5});
        r.Receive(b.player,b.id,new Request {Op="ready",Value=1,Screen=5}.GuestCommand());
        var joined=Wire.Decode<Report>(r.Snapshot(b.player,b.id));
        Check(joined.Playing && joined.NewRules && joined.Level==5 && joined.IsValid(),"modern quick admission");
        Check(new Request { Op="level",Value=1 }.GuestCommand()==null,"guest cannot set level");
    }

    public static void Run()
    {
        CheckVersions();
        int peak=0, snapshots=0, orders=0;
        foreach(int programme in new[]{0,1,2})
        foreach(int size in new[]{2,3,4}) {
            bool waiver=programme==2,party=programme==1;
            uint state=837142u;
            var rooms=new Rooms(()=>unchecked(++state*2654435761u),size==3?"ABCDEF234567":null);
            var clients=new Rooms.Client[size];
            var ids=new long[size];
            var invite="";
            int run=0;
            Report View(int who=0) {
                string data=rooms.Snapshot(clients[who],ids[who]);
                peak=Math.Max(peak,Wire.Utf8.GetByteCount(data));
                var report=Wire.Decode<Report>(data);
                Check(report.IsValid() && report.Expedition && report.Self==who,"snapshot "+run+" "+report.State?.Phase);
                snapshots++;
                return report;
            }
            void Post(int who,string op,int value=0,int when=-1,int turn=0) {
                var cmd=new Request { Op=op,Value=value,Run=when<0?run:when,Screen=turn,Ticket="stripped",Name="stripped" };
                var forward=cmd.GuestCommand();
                Check(forward!=null && forward.Ticket==null && forward.Name==null,"routing "+op);
                Check(rooms.Receive(clients[who],ids[who],forward),op);
            }
            for(int i=0;i<size;i++) {
                var entered=rooms.Enter(new Request { Op=i==0?"create":"join",Code=invite,Protocol=Wire.Protocol,
                    Name="직원"+i,Hero=i,SupportsLobby=true,SupportsTurns=true,SupportsBlack=true,SupportsGold=true,SupportsStunts=true,SupportsMix=true,SupportsSignals=true,SupportsCarry=true,SupportsTraffic=true,SupportsClauses=true,SupportsBands=true,SupportsTape=true,SupportsVisitors=true,SupportsHabits=true,SupportsDetours=true,SupportsRecipes=true,SupportsMasks=true,SupportsRibbons=true,SupportsBooths=true,SupportsTransfers=true,SupportsTandems=true,SupportsBonuses=true,SupportsParades=true,SupportsRescues=true,SupportsDrinks=true,SupportsCharms=true,SupportsDodges=true,SupportsKicks=true,SupportsTunes=true,SupportsScratches=true, Expedition=i==0,Shelf=1|(1<<i),Pin=i });
                Check(entered.error==null,"enter");
                clients[i]=entered.player; ids[i]=entered.id; invite=entered.player.Code;
                if(i==0) {
                    Check(rooms.Enter(new Request {Op="join",Protocol=Wire.Protocol,Code=invite}).error!=null,"old guest");
                    Check(rooms.Enter(new Request {Op="join",Protocol=Wire.Protocol,Code=invite,SupportsStreets=true}).error!=null,"real time guest");
                }
                Check(View(i).Seats[i].Pin==i,"badge");
            }
            Check(View().Shelf==(1<<size)-1,"shared shelf");
            Check(View().NewRules && View().GoldRules && View().StuntRules && View().MixRules && View().SignalRules && View().CarryRules,"current rules advertised");
            int level=size==4?5:size==3?3:2;
            void Level(int seat,int select) {
                Check(rooms.Receive(clients[seat],ids[seat],new Request {Op="level",Value=select,Run=run}),"level command");
            }
            Post(1,"ready",1);
            Level(1,2); Level(0,Shift.Count); Level(0,-1);
            Check(View().Level==0 && View().Seats[1].Ready,"guest or invalid level");
            Level(0,level);
            Check(View().Level==level && View().Seats.All(p=>!p.Ready),"level resets ready");
            Post(1,"ready",1);
            Check(!View().Seats[1].Ready,"old confirmation at a different level");
            Check(rooms.Enter(new Request {Op="join",Code=invite,Protocol=Wire.Protocol,SupportsTurns=true}).error!=null,"old guest at nonstandard shift");
            void Special(int who,int value,int epoch) {
                Check(rooms.Receive(clients[who],ids[who],new Request {Op="party",Value=value,Run=epoch}),"special command");
            }
            Post(1,"ready",1,turn:level);
            Special(1,1,run); Special(0,1,run+1); Special(0,2,run);
            Check(!View().Party && View().Seats[1].Ready,"invalid commands");
            Special(0,1,run);
            Check(View().Party && View().Seats.All(p=>!p.Ready),"special resets approvals");
            Post(1,"ready",1,turn:level);
            Check(!View().Seats[1].Ready,"delayed approval after show change");
            void Sign(int who,int value,int epoch)
            {
                Check(rooms.Receive(clients[who],ids[who],new Request {Op="waiver",Value=value,Run=epoch}),"waiver command");
            }
            Post(1,"ready",1,turn:Shift.Confirmation(level,true));
            Sign(1,1,run); Sign(0,1,run+1); Sign(0,2,run);
            Check(View().Party && !View().Waiver && View().Seats[1].Ready,"reject late/non-host waiver");
            Sign(0,1,run);
            Check(View().Waiver && !View().Party && View().Seats.All(p=>!p.Ready),"replace show and reset approvals");
            Post(1,"ready",1,turn:Shift.Confirmation(level,true));
            Check(!View().Seats[1].Ready,"old special approval after signing");
            if(party) Special(0,1,run);
            else if(!waiver) Sign(0,0,run);
            for(int i=0;i<size;i++) Post(i,"ready",1,turn:Shift.Confirmation(level,party,waiver));
            int zones=0;
            for(run=1;run<=5;run++) {
                var view=View(); var n=view.State.Night;
                Check(view.Playing && view.Run==run && n.Key==0 && !n.HasHighlights && n.Finishes.Length==0,"start without stale highlights");
                Level(0,1);
                Special(0,party?0:1,run);
                Sign(0,waiver?0:1,run);
                Check(n.SpreadRewards,"room uses varied rewards even after reconnect");
                Check(view.ScratchRules && n.Scratches && view.TuneRules && n.Tunes && view.KickRules && n.Kicks && view.DodgeRules && n.Dodges && view.CharmRules && n.Charms && view.DrinkRules && n.Drinks && view.RescueRules && n.Rescues && view.ParadeRules && n.Parades && view.BonusRules && n.Bonuses && view.TandemRules && n.Tandems && view.TransferRules && n.Transfers && view.BoothRules && n.Booths && view.RibbonRules && n.Ribbons && view.MaskRules && n.Masks && view.RecipeRules && n.Recipes && view.DetourRules && n.Detours && view.HabitRules && n.Habits && view.VisitorRules && n.Visitors && view.TapeRules && n.Taped && view.BandRules && n.Armbands && view.ClauseRules && n.Clauses && View().Waiver==waiver && n.Waiver==waiver,"waiver locked in game");
                Check(view.TrafficRules && n.Traffic && view.CarryRules && n.Carries && view.SignalRules && n.Signals && View().Party==party && n.Party==party,"special locked in game");
                Check(view.NewRules && view.GoldRules && view.StuntRules && n.Stunts && view.MixRules && n.MixedGear && view.Level==level && view.State.Turn.Expanded && view.State.Turn.Gold &&
                    view.State.Turn.Level==level && View().Level==level,"level stays fixed");
                var mismatch=View();
                mismatch.Level=0;
                Check(!mismatch.IsValid(),"mismatching level");
                if(run>1) Check((view.Shelf&16)!=0,"new unlock");
                foreach(int id in n.Zones) {
                    Check((zones&(1<<id))==0,"route repeat"); zones|=1<<id;
                }
                int ticks=0,lastKey=-1;
                bool opened=false,requested=false,resumed=false;
                while(true) {
                    Check(++ticks<80000,"clock");
                    view=View(); var s=view.State; n=s.Night;
                    if(s.Phase==Phase.Result) break;
                    if(s.Phase==Phase.Draw && lastKey!=n.Key) {
                        Post(0,Reading.Done,n.Key+1); Post(1,Reading.Done,n.Key,run-1);
                        Check(View().Readers.Count==0,"stale reader");
                        Post(0,Reading.Extend,n.Key);
                        Check(View().Readers.Used,"extra");
                        if(n.GiftRound) {
                            Post(0,"wish",2,run-1); Post(1,"wish",4);
                            Check(View().State.Night.Kits.All(k=>k.Wish==0),"invalid wishes");
                            Post(0,"wish",3);
                            Check(View(1).State.Night.Kits[0].Wish==3,"gift shown");
                            requested=true;
                        }
                        for(int i=0;i<size;i++) Post(i,Reading.Done,n.Key);
                        rooms.Tick();
                        Check(View().State.Phase==Phase.Fight,"ready skip");
                        lastKey=n.Key;
                    }
                    if(!resumed && n.Leg==2 && s.Phase==Phase.Fight && (!waiver || n.Boss && s.Turn.Step==TurnStep.Showing)) {
                        var saved=View(1);
                        rooms.Exit(clients[1],ids[1]);
                        for(int j=0;j<31;j++) rooms.Tick();
                        var request=new Request {Op="resume",Protocol=Wire.Protocol,Code=invite,Ticket=saved.Ticket};
                        Check(rooms.Enter(request).error!=null,"legacy resume");
                        request.SupportsStreets=true;
                        Check(rooms.Enter(request).error!=null,"real time resume");
                        request.SupportsStreets=false; request.SupportsTurns=true; request.SupportsLobby=true;
                        Check(rooms.Enter(request).error!=null,"older rules resume");
                        request.SupportsGold=request.SupportsBlack=true;
                        Check(rooms.Enter(request).error!=null,"cannot drop stunts mid-run");
                        request.SupportsStunts=true;
                        Check(rooms.Enter(request).error!=null,"cannot drop mismatched gear mid-run");
                        request.SupportsMix=true;
                        Check(rooms.Enter(request).error!=null,"cannot drop broadcasts mid-run");
                        request.SupportsSignals=true;
                        Check(rooms.Enter(request).error!=null,"cannot drop packages mid-run");
                        request.SupportsCarry=true;
                        Check(rooms.Enter(request).error!=null,"cannot drop vehicles mid-run");
                        request.SupportsTraffic=true;
                        Check(rooms.Enter(request).error!=null,"cannot drop contracts mid-run");
                        request.SupportsClauses=true;
                        Check(rooms.Enter(request).error!=null,"cannot drop armbands mid-run");
                        request.SupportsBands=true;
                        Check(rooms.Enter(request).error!=null,"cannot drop tape mid-run");
                        request.SupportsTape=true;
                        Check(rooms.Enter(request).error!=null,"cannot drop visitors mid-run");
                        request.SupportsVisitors=true;
                        Check(rooms.Enter(request).error!=null,"cannot drop habits mid-run");
                        request.SupportsHabits=true;
                        Check(rooms.Enter(request).error!=null,"cannot drop detours mid-run");
                        request.SupportsDetours=true;
                        Check(rooms.Enter(request).error!=null,"cannot drop recipes mid-run");
                        request.SupportsRecipes=true;
                        Check(rooms.Enter(request).error!=null,"cannot drop masks mid-run");
                        request.SupportsMasks=true;
                        Check(rooms.Enter(request).error!=null,"cannot drop ribbons mid-run");
                        request.SupportsRibbons=true;
                        Check(rooms.Enter(request).error!=null,"cannot drop booths mid-run");
                        request.SupportsBooths=true;
                        Check(rooms.Enter(request).error!=null,"cannot drop transfers mid-run");
                        request.SupportsTransfers=true;
                        Check(rooms.Enter(request).error!=null,"cannot drop tandem rules mid-run");
                        request.SupportsTandems=true;
                        Check(rooms.Enter(request).error!=null,"cannot drop bonus rules mid-run");
                        request.SupportsBonuses=true;
                        Check(rooms.Enter(request).error!=null,"cannot drop parade rules mid-run");
                        request.SupportsParades=true;
                        Check(rooms.Enter(request).error!=null,"cannot drop rescues mid-run");
                        request.SupportsRescues=true;
                        Check(rooms.Enter(request).error?.Contains("0.53")==true,"cannot drop drinks mid-run");
                        request.SupportsDrinks=true;
                        Check(rooms.Enter(request).error?.Contains("0.54")==true,"cannot drop charms mid-run");
                        request.SupportsCharms=true;
                        Check(rooms.Enter(request).error?.Contains("0.55")==true,"cannot drop dodge mid-run");
                        request.SupportsDodges=true;
                        Check(rooms.Enter(request).error?.Contains("0.57")==true,"cannot drop kick mid-run");
                        request.SupportsKicks=true;
                        Check(rooms.Enter(request).error?.Contains("0.58")==true,"cannot drop repairs mid-run");
                        request.SupportsTunes=true;
                        Check(rooms.Enter(request).error?.Contains("0.60")==true,"cannot drop lottery mid-run");
                        request.SupportsScratches=true;
                        var back=rooms.Enter(request);
                        Check(back.error==null && back.player==clients[1] && back.id!=ids[1],"resume seat");
                        ids[1]=back.id;
                        Check(View(1).State.Night.Id==n.Id && View(1).State.Night.Zones.SequenceEqual(n.Zones) &&
                            View(1).State.Night.Stalls==n.Stalls && View(1).State.Night.Floats==n.Floats &&
                            View(1).State.Night.RescueLog.SequenceEqual(n.RescueLog) &&
                            View(1).State.Night.FizzLog.SequenceEqual(n.FizzLog) &&
                            View(1).State.Night.CharmLog.SequenceEqual(n.CharmLog) &&
                            View(1).State.Night.DodgeLog.SequenceEqual(n.DodgeLog) &&
                            View(1).State.Night.ScratchLog.SequenceEqual(n.ScratchLog) &&
                            View(1).State.Night.TuneLog.SequenceEqual(n.TuneLog) &&
                            View(1).State.Night.KickLog.SequenceEqual(n.KickLog) &&
                            View(1).State.Night.SignScore==n.SignScore,"resume route, drinks, rescues, parades and booths");
                        resumed=true;
                    }
                    if(n.GiftRound && s.Phase==Phase.Replay && !opened) {
                        int giver=n.Kits[0].Giver;
                        Post(giver,"unwrap",0,run-1);
                        Check(View().State.Night.Kits[0].Unwrapped==-1,"late unwrap");
                        Post(giver,"unwrap"); Post(giver,"unwrap");
                        int reward=View().State.Night.Kits[0].Unwrapped;
                        Check(n.Kits[0].Gifts.Contains(reward),"unwrap");
                        opened=true;
                    }
                    Check(s.Turn?.Online==true,"online turns");
                    if(s.Picking) {
                        int id=s.Turn.Id;
                        Post(0,"stamp",5,run-1,id);
                        Post(0,"stamp",6,run,id-1);
                        Post(0,"stamp",7,run,id+1);
                        Post(0,"stamp",4,run,id);
                        Check(View(1).State.Turn.Ready==0,"late, future or invalid stamps");
                        for(int i=0;i<size;i++) {
                            Post(i,"stamp",5+i,run,id);
                            Post(i,"stamp",8-i,run,id);
                        }
                        var locked=View(1).State.Turn;
                        Check(locked.Ready==size && locked.Picks.SequenceEqual(Enumerable.Range(5,size)) &&
                            locked.Stub==0 && locked.Step==TurnStep.Picking,"single sealed pick per seat");
                    }
                    if(s.Phase==Phase.Fight) Post(0,"press",1+ticks%8);
                    for(int t=0;t<13;t++) rooms.Tick();
                }
                Check(requested && opened && resumed && n.Settled==6 && view.CanRegroup,"complete");
                if(party) Check(n.StreetShows==SignalTicket.All && n.BossShows==SignalTicket.All,"12 shows");
                if(waiver) Check(n.Signed==ClauseTicket.All && !n.Scored && n.PaidClauses==0,"six bosses signed");
                var missing=View(); missing.HabitRules=false;
                Check(!missing.IsValid(),"room missing habit agreement");
                var friendNotes=View(1).State.Night;
                Check(n.HasHighlights && n.Highlights.Length==4*size &&
                    friendNotes.Highlights.SequenceEqual(n.Highlights),"rejoined guest has all individual peaks");
                Check(n.Finishes.Length==n.Played && friendNotes.Finishes.SequenceEqual(n.Finishes),
                    "rejoined guest has last contact of every played fight");
                Check(friendNotes.BonusLog.SequenceEqual(n.BonusLog),"same bonus notes after reconnect");
                Check(friendNotes.PairLog.SequenceEqual(n.PairLog),"same tandem outcomes after reconnect");
                var corruptHistory=View();
                corruptHistory.State.Night.Finishes=n.Finishes.Skip(1).ToArray();
                Check(!corruptHistory.IsValid(),"truncated route");
                var corruptPeak=View();
                corruptPeak.State.Night.Highlights[0].Turn=-1;
                Check(!corruptPeak.IsValid(),"negative highlight turn");
                var olderHost=View();
                olderHost.State.Night.Finishes=null;
                Check(olderHost.IsValid(),"0.45 sends highlights but no finishes");
                olderHost.State.Night.Highlights=null;
                Check(olderHost.IsValid(),"old host sends only totals");
                Check(friendNotes.PaidMenus==n.PaidMenus && (n.Scored?n.FiredMenus:0)==n.PaidMenus,
                    "same signed menu after reconnect, no special credit");
                if(n.PaidMenus!=0) orders++;
                var forged=View(); forged.State.Night.PaidMenus|=1<<size;
                Check(!forged.IsValid(),"only seats in the current room can receive credit");
                string endData=Wire.Encode(view);
                Check(!endData.Contains("SelfMenus") && !endData.Contains("PeerMenus") &&
                    !endData.Contains("Discoveries"),"personal menu collection stays local");
                Check(n.Kits.Select(k=>k.Habit).SequenceEqual(friendNotes.Kits.Select(k=>k.Habit)),"same first impressions and habits");
                var badNote=View(); badNote.State.Night.Kits[0].Habit.Log|=1<<13;
                Check(!badNote.IsValid(),"seventh habit stamp");
                var old=View(); old.VisitorRules=false;
                Check(!old.IsValid(),"room missing visitor agreement");
                var peerTurn=View(1).State.Turn;
                Check(view.State.Turn.VisitorCount==peerTurn.VisitorCount && view.State.Turn.VisitorMask==peerTurn.VisitorMask,
                    "visitor receipts after rejoin");
                var noTape=View(); noTape.TapeRules=false;
                Check(!noTape.IsValid(),"room missing tape agreement");
                var taped=View(1).State.Night;
                Check(n.Kits.Select(k=>k.TapeLog).SequenceEqual(taped.Kits.Select(k=>k.TapeLog)),"same tape receipts");
                var badRoll=View(); badRoll.State.Night.Kits[0].TapeLog|=15;
                Check(!badRoll.IsValid(),"impossible tape stamp");
                var absent=View(); absent.BandRules=false;
                Check(!absent.IsValid(),"room missing band agreement");
                Check(n.Bands.Length==6 && n.Bands.Count(b=>b.Assigned)==NightCatalog.Bits(n.Visited&0x222222),"armbands visited");
                if(n.Bands.Any(b=>b.Used)) {
                    var peer=View(1).State.Night;
                    Check(peer.Bands.SequenceEqual(n.Bands),"same stamped incidents on all seats");
                    var damaged=View();
                    damaged.State.Night.Bands[Array.FindIndex(n.Bands,b=>b.Used)].Change++;
                    Check(!damaged.IsValid(),"modified arm band after result");
                }
                var unsigned=View(); unsigned.Waiver=!waiver;
                Check(!unsigned.IsValid(),"waiver mismatch");
                var stale=View(); stale.Party=!party;
                Check(!stale.IsValid(),"party mismatch");
                var broken=View();
                broken.State.Night.Kits[0].Gifts[0]=-1;
                Check(!broken.IsValid(),"bad reply");
                Post(0,"inviteFilm",0);
                Check(View().Show==null,"quick film not allowed");
                for(int i=0;i<size;i++) {
                    var end=View(i);
                    Check(end.State.Night.Id==n.Id && end.State.Night.Victories==n.Victories &&
                        end.State.Night.Highlights.SequenceEqual(n.Highlights) &&
                        end.State.Night.Finishes.SequenceEqual(n.Finishes),"result, finishes and highlights");
                    Post(i,"restock",17); Post(i,"next",run==5?2:1);
                }
            }
            Check(zones==(1<<30)-1 && !View().Playing && View().Code==invite,"regroup");
        }
        Check(orders>0,"at least one earned menu in real rooms");
        Console.WriteLine($"MENU_ROOM_OK issued={orders} unscored=30");
        Check(peak<32768,"payload");
        Console.WriteLine($"NIGHT ROOMS PASS | turns, 2-4 players × 5 runs × standard/special/waiver, gift, rejoin, 30 zones, shared shelf, {snapshots} snapshots, peak {peak} B");
    }
}
