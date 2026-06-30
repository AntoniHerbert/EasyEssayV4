import { useState, useEffect } from "react";
import { Drawer, DrawerContent } from "@/components/ui/drawer";

interface MobileReviewDrawerProps {
  children: React.ReactNode;
}

export function MobileReviewDrawer({ children }: MobileReviewDrawerProps) {
  const defaultSnap = "200px";
  const snapPoints = [defaultSnap, 0.2, 0.4, 0.5, 0.6, 0.7, 1.0];
  
  const [snap, setSnap] = useState<string | number | null>(defaultSnap);

  useEffect(() => {
    let lastScrollY = window.scrollY;

    const handleScroll = () => {
      if (Math.abs(window.scrollY - lastScrollY) > 10) {
        if (snap !== defaultSnap) {
          setSnap(defaultSnap);
        }
        lastScrollY = window.scrollY;
      }
    };

    window.addEventListener("scroll", handleScroll, { passive: true });
    return () => window.removeEventListener("scroll", handleScroll);
  }, [snap]);

  const getHiddenHeight = () => {
    if (snap === defaultSnap) return `calc(100dvh - ${defaultSnap})`;
    if (typeof snap === "number") return `${100 - snap * 100}dvh`;
    return "0px";
  };

  

  return (
    <Drawer
      open={true}
      dismissible={false} 
      modal={false} 
      snapPoints={snapPoints}
      activeSnapPoint={snap}
      setActiveSnapPoint={setSnap}
    >
      <DrawerContent className="fixed bottom-0 left-0 right-0 z-50 bg-background border-t shadow-[0_-10px_40px_rgba(0,0,0,0.1)] h-[85vh] flex flex-col focus:outline-none">
        
        {/* ÁREA DE ARRASTE (HEADER) */}

        <div className="h-3">
        </div>

        
        {/* ÁREA DE CONTEÚDO SCROLLÁVEL */}
        <div 
          className="overflow-y-auto px-4 pb-4 flex-1 pointer-events-auto overscroll-none"
          data-vaul-no-drag
        >
          {children}
            <div 
            style={{ height: getHiddenHeight() }} 
            className="w-full flex-shrink-0 transition-all duration-300"
            aria-hidden="true"
          />
        </div>




        
      </DrawerContent>
    </Drawer>
  );
}